using Microsoft.Extensions.Logging;
using NPoco;
using Ph.Dashboards.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.Dashboards.Services
{
    /// <summary>
    /// Service for querying user references in the database and safely deleting users
    /// </summary>
    public sealed class UserReferencesService
    {
        private readonly IScopeProvider scopeProvider;
        private readonly IUserService userService;
        private readonly ILogger<UserReferencesService> logger;

        // Tables with critical references that prevent deletion (use userId int column)
        private static readonly Dictionary<string, (string Column, string Description)> criticalTables = new()
        {
            { "umbracoContentVersion", ("userId", "Content version history") },
            { "umbracoContentVersionCultureVariation", ("availableUserId", "Culture variation history") },
            { "umbracoNode", ("nodeUser", "Content/media ownership") },
            { "umbracoLog", ("userId", "Audit log entries") },
            { "umbracoAudit", ("performingUserId", "Audit trail (performer)") }
        };

        // Tables that use userOrMemberKey (GUID) instead of userId (int)
        // These need special handling with the user's Key property
        private static readonly Dictionary<string, (string Column, string Description)> guidBasedTables = new()
        {
            { "umbracoExternalLogin", ("userOrMemberKey", "External login providers") },
            { "umbracoTwoFactorLogin", ("userOrMemberKey", "Two-factor authentication") }
        };

        // Tables with non-critical references that can be cleaned up (use userId int column)
        // Note: umbracoExternalLogin and umbracoTwoFactorLogin use userOrMemberKey (GUID) - handled separately
        private static readonly Dictionary<string, (string Column, string Description)> cleanupTables = new()
        {
            { "umbracoUser2NodeNotify", ("userId", "Node notification subscriptions") },
            { "umbracoUser2UserGroup", ("userId", "User group memberships") },
            { "umbracoUserLogin", ("userId", "Login history") },
            { "umbracoUserStartNode", ("userId", "Start node permissions") }
        };

        public UserReferencesService(IScopeProvider scopeProvider, IUserService userService, ILogger<UserReferencesService> logger)
        {
            this.scopeProvider = scopeProvider;
            this.userService = userService;
            this.logger = logger;
        }

        /// <summary>
        /// Gets all disabled users with their reference counts
        /// </summary>
        public async Task<List<UserReferenceInfo>> GetDisabledUsersWithReferencesAsync()
        {
            var users = new List<UserReferenceInfo>();

            // Get all users from Umbraco and filter to disabled only
            var allUsers = userService.GetAll(0, int.MaxValue, out _)
                .Where(u => !u.IsApproved);

            using var scope = scopeProvider.CreateScope(autoComplete: true);

            foreach (var user in allUsers)
            {
                var criticalCount = await GetCriticalReferenceCountAsync(scope.Database, user.Id);

                users.Add(new UserReferenceInfo
                {
                    Id = user.Id,
                    Key = user.Key,
                    Name = user.Name ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    Username = user.Username ?? string.Empty,
                    IsDisabled = true,
                    IsLockedOut = user.IsLockedOut,
                    LastLoginDate = user.LastLoginDate,
                    CriticalReferenceCount = criticalCount
                });
            }

            return users;
        }

        /// <summary>
        /// Gets detailed reference information for a specific user
        /// </summary>
        public async Task<UserReferenceDetails?> GetUserReferencesAsync(int userId)
        {
            var user = userService.GetUserById(userId);

            if (user == null)
            {
                return null;
            }

            var details = new UserReferenceDetails
            {
                UserId = userId,
                UserName = user.Name ?? string.Empty,
                Email = user.Email ?? string.Empty
            };

            using var scope = scopeProvider.CreateScope(autoComplete: true);

            // Check critical tables
            foreach (var table in criticalTables)
            {
                if (scope.SqlContext.SqlSyntax.DoesTableExist(scope.Database, table.Key))
                {
                    var count = await GetReferenceCountAsync(scope.Database, table.Key, table.Value.Column, userId);
                    details.References.Add(new UserReferenceTable
                    {
                        TableName = table.Key,
                        ColumnName = table.Value.Column,
                        Count = count,
                        IsCritical = true,
                        Description = table.Value.Description
                    });
                }
            }

            // Check cleanup tables
            foreach (var table in cleanupTables)
            {
                if (scope.SqlContext.SqlSyntax.DoesTableExist(scope.Database, table.Key))
                {
                    var count = await GetReferenceCountAsync(scope.Database, table.Key, table.Value.Column, userId);
                    details.References.Add(new UserReferenceTable
                    {
                        TableName = table.Key,
                        ColumnName = table.Value.Column,
                        Count = count,
                        IsCritical = false,
                        Description = table.Value.Description
                    });
                }
            }

            // Check GUID-based tables (use user.Key instead of userId)
            foreach (var table in guidBasedTables)
            {
                if (scope.SqlContext.SqlSyntax.DoesTableExist(scope.Database, table.Key))
                {
                    var count = await GetReferenceCountByGuidAsync(scope.Database, table.Key, table.Value.Column, user.Key);
                    details.References.Add(new UserReferenceTable
                    {
                        TableName = table.Key,
                        ColumnName = table.Value.Column,
                        Count = count,
                        IsCritical = false,
                        Description = table.Value.Description
                    });
                }
            }

            return details;
        }

        /// <summary>
        /// Gets a list of active users that can receive reassigned references
        /// </summary>
        public List<UserReferenceInfo> GetActiveUsersForReassignment(int excludeUserId)
        {
            var users = new List<UserReferenceInfo>();

            var allUsers = userService.GetAll(0, int.MaxValue, out _)
                .Where(u => u.IsApproved && u.Id != excludeUserId)
                .OrderBy(u => u.Name);

            foreach (var user in allUsers)
            {
                users.Add(new UserReferenceInfo
                {
                    Id = user.Id,
                    Key = user.Key,
                    Name = user.Name ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    Username = user.Username ?? string.Empty,
                    IsDisabled = false,
                    IsLockedOut = user.IsLockedOut,
                    LastLoginDate = user.LastLoginDate,
                    CriticalReferenceCount = 0
                });
            }

            return users;
        }

        /// <summary>
        /// Reassigns all critical references from one user to another (without deleting)
        /// </summary>
        public async Task<(bool Success, string Message, int TotalReassigned)> ReassignReferencesAsync(int userId, int reassignToUserId)
        {
            if (userId == reassignToUserId)
            {
                return (false, "Cannot reassign references to the same user.", 0);
            }

            var user = userService.GetUserById(userId);
            if (user == null)
            {
                return (false, "User not found.", 0);
            }

            var targetUser = userService.GetUserById(reassignToUserId);
            if (targetUser == null)
            {
                return (false, "Target user for reassignment not found.", 0);
            }

            if (!targetUser.IsApproved)
            {
                return (false, "Cannot reassign to a disabled user.", 0);
            }

            using var scope = scopeProvider.CreateScope();

            try
            {
                var totalReassigned = 0;

                foreach (var table in criticalTables)
                {
                    if (scope.SqlContext.SqlSyntax.DoesTableExist(scope.Database, table.Key))
                    {
                        var count = await scope.Database.ExecuteAsync(
                            new Sql($"UPDATE {table.Key} SET {table.Value.Column} = @0 WHERE {table.Value.Column} = @1", reassignToUserId, userId));

                        if (count > 0)
                        {
                            totalReassigned += count;
                            logger.LogInformation("Reassigned {Count} references in {Table} from user {FromUserId} to user {ToUserId}",
                                count, table.Key, userId, reassignToUserId);
                        }
                    }
                }

                scope.Complete();

                logger.LogInformation("Successfully reassigned {TotalCount} references from user {UserId} ({UserName}) to user {TargetUserId} ({TargetUserName})",
                    totalReassigned, userId, user.Name, reassignToUserId, targetUser.Name);

                return (true, $"{totalReassigned} reference(s) have been reassigned from '{user.Name}' to '{targetUser.Name}'. The user can now be deleted.", totalReassigned);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error reassigning references from user {UserId}", userId);
                return (false, $"Error reassigning references: {ex.Message}", 0);
            }
        }

        /// <summary>
        /// Deletes a user if they have no critical references
        /// </summary>
        /// <returns>A tuple with success flag and message</returns>
        public async Task<(bool Success, string Message)> DeleteUserAsync(int userId, int currentUserId)
        {
            // Prevent deleting yourself
            if (userId == currentUserId)
            {
                return (false, "You cannot delete your own account.");
            }

            var user = userService.GetUserById(userId);

            if (user == null)
            {
                return (false, "User not found.");
            }

            // Check if this is the last admin
            var adminGroup = userService.GetUserGroupByAlias("admin");
            if (adminGroup != null && user.Groups.Any(g => g.Alias == "admin"))
            {
                var adminUsers = userService.GetAllInGroup(adminGroup.Id);
                if (adminUsers.Count() <= 1)
                {
                    return (false, "Cannot delete the last administrator.");
                }
            }

            using var scope = scopeProvider.CreateScope(autoComplete: true);

            // Check for critical references
            var criticalCount = await GetCriticalReferenceCountAsync(scope.Database, userId);

            if (criticalCount > 0)
            {
                return (false, $"Cannot delete user. They have {criticalCount} critical references (content ownership, audit logs, etc.).");
            }

            try
            {
                // Use Umbraco's IUserService to properly delete the user
                // This handles: events, cache invalidation, related cleanup tables, audit trail
                userService.Delete(user, true);

                logger.LogInformation("Successfully deleted user {UserId} ({UserName}) via IUserService", userId, user.Name);

                return (true, $"User '{user.Name}' has been permanently deleted.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting user {UserId}", userId);
                return (false, $"Error deleting user: {ex.Message}");
            }
        }

        /// <summary>
        /// Gets the actual data from a reference table for a specific user
        /// </summary>
        public async Task<UserReferenceData?> GetReferenceDataAsync(int userId, string tableName, int maxRows = 100)
        {
            // Validate maxRows to prevent abuse
            maxRows = Math.Clamp(maxRows, 1, 500);

            // Check if this is a GUID-based table
            var isGuidBased = guidBasedTables.TryGetValue(tableName, out var guidTableInfo);

            // Validate table name is in our allowed list
            var allTables = criticalTables.Concat(cleanupTables).ToDictionary(x => x.Key, x => x.Value);

            if (!allTables.TryGetValue(tableName, out var tableInfo) && !isGuidBased)
            {
                return null;
            }

            // Get user for GUID-based tables
            var user = isGuidBased ? userService.GetUserById(userId) : null;
            if (isGuidBased && user == null)
            {
                return null;
            }

            var columnInfo = isGuidBased ? guidTableInfo : tableInfo;

            using var scope = scopeProvider.CreateScope(autoComplete: true);

            try
            {
                var result = new UserReferenceData
                {
                    TableName = tableName,
                    Description = columnInfo.Description
                };

                // Get total count (use appropriate parameter type)
                if (isGuidBased)
                {
                    result.TotalCount = await scope.Database.ExecuteScalarAsync<int>(
                        new Sql($"SELECT COUNT(*) FROM {tableName} WHERE {columnInfo.Column} = @0", user!.Key));
                }
                else
                {
                    result.TotalCount = await scope.Database.ExecuteScalarAsync<int>(
                        new Sql($"SELECT COUNT(*) FROM {tableName} WHERE {columnInfo.Column} = @0", userId));
                }

                if (result.TotalCount == 0)
                {
                    return result;
                }

                // Build query based on table to get useful columns
                var query = isGuidBased
                    ? GetGuidTableQuery(tableName, columnInfo.Column, user!.Key, maxRows)
                    : GetTableQuery(tableName, columnInfo.Column, userId, maxRows);
                var rows = await scope.Database.FetchAsync<dynamic>(query);

                if (rows.Count > 0)
                {
                    // Get column names from first row
                    var firstRow = (IDictionary<string, object>)rows[0];
                    result.Columns = firstRow.Keys.ToList();

                    // Convert rows to list of dictionaries
                    foreach (var row in rows)
                    {
                        var dict = (IDictionary<string, object>)row;
                        result.Rows.Add(dict.ToDictionary(k => k.Key, k => (object?)k.Value));
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error fetching reference data from {Table} for user {UserId}", tableName, userId);
                return null;
            }
        }

        private static Sql GetTableQuery(string tableName, string userColumn, int userId, int maxRows)
        {
            // Custom queries for each table to show useful information
            return tableName switch
            {
                "umbracoContentVersion" => new Sql($@"
                    SELECT TOP {maxRows} cv.id, cv.versionDate, n.text as NodeName, n.nodeObjectType
                    FROM umbracoContentVersion cv
                    INNER JOIN umbracoNode n ON cv.nodeId = n.id
                    WHERE cv.{userColumn} = @0
                    ORDER BY cv.versionDate DESC", userId),

                "umbracoContentVersionCultureVariation" => new Sql($@"
                    SELECT TOP {maxRows} cvcv.id, cvcv.name, cvcv.date, cvcv.culture
                    FROM umbracoContentVersionCultureVariation cvcv
                    WHERE cvcv.{userColumn} = @0
                    ORDER BY cvcv.date DESC", userId),

                "umbracoNode" => new Sql($@"
                    SELECT TOP {maxRows} n.id, n.text as Name, n.createDate, n.nodeObjectType, n.path
                    FROM umbracoNode n
                    WHERE n.{userColumn} = @0
                    ORDER BY n.createDate DESC", userId),

                "umbracoLog" => new Sql($@"
                    SELECT TOP {maxRows} l.id, l.Datestamp, l.logHeader, l.logComment, n.text as NodeName
                    FROM umbracoLog l
                    LEFT JOIN umbracoNode n ON l.nodeId = n.id
                    WHERE l.{userColumn} = @0
                    ORDER BY l.Datestamp DESC", userId),

                "umbracoUser2NodeNotify" => new Sql($@"
                    SELECT TOP {maxRows} un.nodeId, n.text as NodeName, un.action
                    FROM umbracoUser2NodeNotify un
                    INNER JOIN umbracoNode n ON un.nodeId = n.id
                    WHERE un.{userColumn} = @0
                    ORDER BY un.nodeId", userId),

                "umbracoUser2UserGroup" => new Sql($@"
                    SELECT TOP {maxRows} uug.userGroupId, ug.userGroupName, ug.userGroupAlias
                    FROM umbracoUser2UserGroup uug
                    INNER JOIN umbracoUserGroup ug ON uug.userGroupId = ug.id
                    WHERE uug.{userColumn} = @0
                    ORDER BY ug.userGroupName", userId),

                "umbracoUserLogin" => new Sql($@"
                    SELECT TOP {maxRows} ul.sessionId, ul.loggedInUtc, ul.loggedOutUtc, ul.ipAddress
                    FROM umbracoUserLogin ul
                    WHERE ul.{userColumn} = @0
                    ORDER BY ul.loggedInUtc DESC", userId),

                "umbracoUserStartNode" => new Sql($@"
                    SELECT TOP {maxRows} usn.startNode, n.text as NodeName, usn.startNodeType
                    FROM umbracoUserStartNode usn
                    INNER JOIN umbracoNode n ON usn.startNode = n.id
                    WHERE usn.{userColumn} = @0
                    ORDER BY usn.startNodeType, usn.startNode", userId),

                "umbracoAudit" => new Sql($@"
                    SELECT TOP {maxRows} a.id, a.eventDateUtc, a.eventType, a.eventDetails
                    FROM umbracoAudit a
                    WHERE a.{userColumn} = @0
                    ORDER BY a.eventDateUtc DESC", userId),

                _ => new Sql($"SELECT TOP {maxRows} * FROM {tableName} WHERE {userColumn} = @0 ORDER BY 1", userId)
            };
        }

        private static Sql GetGuidTableQuery(string tableName, string userColumn, Guid userKey, int maxRows)
        {
            // Queries for tables that use userOrMemberKey (GUID) instead of userId (int)
            return tableName switch
            {
                "umbracoExternalLogin" => new Sql($@"
                    SELECT TOP {maxRows} el.id, el.loginProvider, el.providerKey, el.createDate
                    FROM umbracoExternalLogin el
                    WHERE el.{userColumn} = @0
                    ORDER BY el.createDate DESC", userKey),

                "umbracoTwoFactorLogin" => new Sql($@"
                    SELECT TOP {maxRows} tfl.id, tfl.providerName
                    FROM umbracoTwoFactorLogin tfl
                    WHERE tfl.{userColumn} = @0
                    ORDER BY tfl.providerName", userKey),

                _ => new Sql($"SELECT TOP {maxRows} * FROM {tableName} WHERE {userColumn} = @0 ORDER BY 1", userKey)
            };
        }

        private static async Task<int> GetCriticalReferenceCountAsync(IUmbracoDatabase database, int userId)
        {
            int total = 0;

            foreach (var table in criticalTables)
            {
                total += await GetReferenceCountAsync(database, table.Key, table.Value.Column, userId);
            }

            return total;
        }

        private static async Task<int> GetReferenceCountAsync(IUmbracoDatabase database, string tableName, string columnName, int userId)
        {
            try
            {
                return await database.ExecuteScalarAsync<int>(
                    new Sql($"SELECT COUNT(*) FROM {tableName} WHERE {columnName} = @0", userId));
            }
            catch
            {
                return 0;
            }
        }

        private static async Task<int> GetReferenceCountByGuidAsync(IUmbracoDatabase database, string tableName, string columnName, Guid userKey)
        {
            try
            {
                return await database.ExecuteScalarAsync<int>(
                    new Sql($"SELECT COUNT(*) FROM {tableName} WHERE {columnName} = @0", userKey));
            }
            catch
            {
                return 0;
            }
        }
    }
}
