using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Services;

namespace Ph.Modules.Services.Migrations.UserEmails
{
    /// <summary>
    /// Hacky service to migrate user logins
    /// </summary>
    public sealed class UserMigrationService
    {
        private readonly IUserService userService;
        private readonly ILogger<UserMigrationService> logger;

        public UserMigrationService(IUserService userService, ILogger<UserMigrationService> logger)
        {
            this.userService = userService;
            this.logger = logger;
        }

        private static readonly Dictionary<string, string> EmailMapping = new(StringComparer.OrdinalIgnoreCase)
        {
            { "heather@ph-creative.com" , "heather.jackson@happydance.love" },
            { "dan@ph-creative.com", "dan.booth@happydance.love" },
            { "jim@ph-creative.com", "jim.taylor@happydance.love" },
            { "luke@ph-creative.com", "luke.power@happydance.love" },
            { "michelle@ph-creative.com", "michelle.riches@happydance.love" },
            { "david@ph-creative.com" , "david.challener@happydance.love" },
            { "anthony@ph-creative.com" , "ant.whitelaw@happydance.love" }
        };

        private static readonly List<string> UsersToDisable = new()
        {
            "aaron@ph-creative.com",
            "Olusegun.Orija@ph-creative.com",
            "Paul.Wright@ph-creative.com",
            "Jon.Dunfee@ph-creative.com"
        };

        /// <summary>
        /// Gets a list of all users with a @ph-creative.com login
        /// </summary>
        /// <returns>A list of matching users</returns>
        public List<IUser> GetAllPhUsers()
        {
            var allUsers = userService.GetAll(0, 256, out long total);
            var phUsers = allUsers.Where(u => u.Email.EndsWith("@ph-creative.com", StringComparison.OrdinalIgnoreCase)).ToList();
            return phUsers;
        }

        /// <summary>
        /// Updates all Ph users to HD users and disables those that have left
        /// </summary>
        /// <param name="reportOnly">When reportOnly is true then it doesn't perform the action, just updates the user objects in the list</param>
        /// <returns>A list of affected users</returns>
        public List<IUser> UpdateUsersToHappyDance(bool reportOnly = false)
        {
            var users = GetAllPhUsers();

            logger.LogInformation("User Migrator: Update Ph Users to HappyDance started. Found {count} users with a @ph-creative.com login...", users.Count);

            foreach (var user in users)
            {
                if (!reportOnly)
                {
                    if (UserShouldBeDisabled(user))
                    {
                        userService.Delete(user, false);
                        logger.LogInformation("User Migrator: Disabled the user {user} {email}", user.Username, user.Email);
                    }
                }

                UpdateUserToHappyDance(user);

                if (!reportOnly)
                {
                    userService.Save(user);
                }
            }

            logger.LogInformation("User Migrator: Finished the user migration from Ph to HappyDance.");

            return users;
        }

        /// <summary>
        /// Updates an indvidual user from Ph to HD
        /// </summary>
        /// <param name="user">The user to update</param>
        public void UpdateUserToHappyDance(IUser user)
        {
            string hdEmail = string.Empty;

            if (EmailMapping.TryGetValue(user.Email, out string? email))
            {
                hdEmail = email;
            }

            if (string.IsNullOrEmpty(hdEmail) && EmailMapping.TryGetValue(user.Username, out email))
            {
                hdEmail = email;
            }

            if (string.IsNullOrEmpty(hdEmail))
            {
                hdEmail = user.Email.Replace("@ph-creative.com", "@happydance.love", StringComparison.OrdinalIgnoreCase);
            }

            if (!string.IsNullOrEmpty(hdEmail))
            {
                logger.LogInformation("User Migrator: About to change {phuser} to {hduser}", user.Email, hdEmail);

                user.Username = hdEmail;
                user.Email = hdEmail;
            }
        }

        /// <summary>
        /// Checks if this user should be disabled
        /// </summary>
        /// <param name="user">The user to check</param>
        /// <returns>True if the user account should be disabled</returns>
        public static bool UserShouldBeDisabled(IUser user)
        {
            return user.UserState != UserState.Disabled && UsersToDisable.Contains(user.Email, StringComparer.OrdinalIgnoreCase) || UsersToDisable.Contains(user.Username, StringComparer.OrdinalIgnoreCase);
        }
    }
}
