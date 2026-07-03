using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Security;

namespace Ph.Modules.Composers.RoleBasedHidingNotification
{
    /// <summary>
    /// Helper class for role-based hiding functionality
    /// </summary>
    internal static class RoleBasedHidingHelper
    {
        /// <summary>
        /// Checks if the current user belongs to any of the configured admin groups
        /// </summary>
        /// <param name="backOfficeSecurityAccessor">The backoffice security accessor</param>
        /// <param name="config">The role-based hiding configuration</param>
        /// <returns>True if user is in an admin group, false otherwise</returns>
        public static bool IsUserInAdminGroup(
            IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
            RoleBasedHidingConfig config)
        {
            var currentUser = backOfficeSecurityAccessor.BackOfficeSecurity?.CurrentUser;

            if (currentUser == null)
            {
                return false;
            }

            var adminGroups = config.AdminGroups;

            if (adminGroups == null || adminGroups.Length == 0)
            {
                return false;
            }

            var userGroups = currentUser.Groups?.Select(g => g.Alias) ?? [];

            return userGroups.Any(userGroup =>
                adminGroups.Contains(userGroup, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Determines if a property should be hidden based on configuration
        /// </summary>
        /// <param name="contentTypeAlias">The document type alias</param>
        /// <param name="propertyAlias">The property alias</param>
        /// <param name="hiddenProperties">Array of hidden property patterns</param>
        /// <returns>True if the property should be hidden</returns>
        public static bool ShouldHideProperty(string contentTypeAlias, string propertyAlias, string[] hiddenProperties)
        {
            foreach (var hiddenProperty in hiddenProperties)
            {
                if (string.IsNullOrWhiteSpace(hiddenProperty))
                {
                    continue;
                }

                var parts = hiddenProperty.Split(':');

                if (parts.Length != 2)
                {
                    continue;
                }

                var docTypePattern = parts[0].Trim();
                var propAlias = parts[1].Trim();

                // Check if property alias matches
                if (!propAlias.Equals(propertyAlias, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Wildcard matches all doc types
                if (docTypePattern == "*")
                {
                    return true;
                }

                // Specific doc type match
                if (docTypePattern.Equals(contentTypeAlias, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
