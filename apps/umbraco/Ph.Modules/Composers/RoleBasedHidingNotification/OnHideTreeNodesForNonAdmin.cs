using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;

namespace Ph.Modules.Composers.RoleBasedHidingNotification
{
    /// <summary>
    /// Hides configured content tree nodes from non-admin users.
    /// </summary>
    /// <remarks>
    /// Nodes can be hidden by ID or by document type alias.
    /// Configuration is in appsettings.json under PhCreative:RoleBasedHiding.
    ///
    /// Example configuration:
    /// <code>
    /// "RoleBasedHiding": {
    ///   "AdminGroups": ["admin"],
    ///   "HiddenNodeIds": [1050, 1051],
    ///   "HiddenDocTypeAliases": ["adminSettings", "sensitiveConfig"]
    /// }
    /// </code>
    /// </remarks>
    public class OnHideTreeNodesForNonAdmin : INotificationHandler<TreeNodesRenderingNotification>
    {
        private readonly IBackOfficeSecurityAccessor backOfficeSecurityAccessor;
        private readonly IOptions<RoleBasedHidingConfig> config;

        public OnHideTreeNodesForNonAdmin(
            IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
            IOptions<RoleBasedHidingConfig> config)
        {
            this.backOfficeSecurityAccessor = backOfficeSecurityAccessor;
            this.config = config;
        }

        public void Handle(TreeNodesRenderingNotification notification)
        {
            // Only filter content tree nodes
            if (!notification.TreeAlias.Equals(Constants.Trees.Content))
            {
                return;
            }

            var hiddenNodeIds = config.Value.HiddenNodeIds ?? [];
            var hiddenDocTypeAliases = config.Value.HiddenDocTypeAliases ?? [];

            if (hiddenNodeIds.Length == 0 && hiddenDocTypeAliases.Length == 0)
            {
                return;
            }

            if (RoleBasedHidingHelper.IsUserInAdminGroup(backOfficeSecurityAccessor, config.Value))
            {
                return;
            }

            notification.Nodes.RemoveAll(node =>
            {
                // Check if node ID is in hidden list
                if (int.TryParse(node.Id?.ToString(), out int nodeId) && hiddenNodeIds.Contains(nodeId))
                {
                    return true;
                }

                // Check if node's content type is in hidden list
                if (node.AdditionalData.TryGetValue("contentType", out var contentType))
                {
                    var contentTypeAlias = contentType?.ToString();

                    if (!string.IsNullOrEmpty(contentTypeAlias) &&
                        hiddenDocTypeAliases.Contains(contentTypeAlias, StringComparer.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }

                return false;
            });
        }
    }
}
