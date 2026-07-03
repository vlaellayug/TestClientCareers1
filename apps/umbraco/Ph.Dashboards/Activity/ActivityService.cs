using Microsoft.Extensions.Logging;
using NPoco;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.Dashboards.Activity
{
    /// <summary>
    /// Used to get Umbraco log activity, optionally filtered by users
    /// </summary>
    public sealed class ActivityService
    {
        private readonly IScopeProvider scopeProvider;
        private readonly ILogger<ActivityService> logger;

        public ActivityService(IScopeProvider scopeProvider, ILogger<ActivityService> logger)
        {
            this.scopeProvider = scopeProvider;
            this.logger = logger;
        }

        public List<LogEntry> GetLogActivity(int? userId = null, int maxItems = 20)
        {
            string baseSql = $"SELECT TOP {maxItems} ul.[id],ul.[userId],ul.[NodeId],ul.[Datestamp],ul.[logHeader],ul.[logComment],un.[text] as NodeName,uu.userName,uu.userEmail,uu.avatar as userAvatar " +
                "FROM umbracoLog as ul " +
                "INNER JOIN umbracoNode as un ON un.id = ul.NodeId " +
                "INNER JOIN umbracoUser as uu ON uu.id = ul.userId " +
                "WHERE ul.userId is not NULL AND ul.nodeId is not NULL AND ul.nodeId > 0 AND ul.entityType = 'Document' ";

            var query = new Sql(baseSql);

            if (userId != null)
            {
                query = query.Append(" AND ul.userId = @0", userId);
            }

            query = query.OrderBy("ul.Datestamp DESC");

            using (var scope = this.scopeProvider.CreateScope(autoComplete: true))
            {
                try
                {
                    return scope.Database.Fetch<LogEntry>(query);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error executing Log Activity SQL query: {query} ", query.ToString());
                    return new List<LogEntry>();
                }
            }
        }
    }
}
