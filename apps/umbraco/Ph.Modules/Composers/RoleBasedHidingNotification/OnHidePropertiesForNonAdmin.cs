using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;

namespace Ph.Modules.Composers.RoleBasedHidingNotification
{
    /// <summary>
    /// Hides configured properties from non-admin users in the content editor.
    /// </summary>
    /// <remarks>
    /// Properties are specified in appsettings.json under PhCreative:RoleBasedHiding:HiddenProperties.
    /// Format: "docTypeAlias:propertyAlias" or "*:propertyAlias" for all document types.
    ///
    /// Example configuration:
    /// <code>
    /// "RoleBasedHiding": {
    ///   "AdminGroups": ["admin"],
    ///   "HiddenProperties": ["*:footerSeoTextLabel", "siteSettings:footerPoweredBy"]
    /// }
    /// </code>
    /// </remarks>
    public class OnHidePropertiesForNonAdmin : INotificationHandler<SendingContentNotification>
    {
        private readonly IBackOfficeSecurityAccessor backOfficeSecurityAccessor;
        private readonly IOptions<RoleBasedHidingConfig> config;

        public OnHidePropertiesForNonAdmin(
            IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
            IOptions<RoleBasedHidingConfig> config)
        {
            this.backOfficeSecurityAccessor = backOfficeSecurityAccessor;
            this.config = config;
        }

        public void Handle(SendingContentNotification notification)
        {
            var hiddenProperties = config.Value.HiddenProperties;

            if (hiddenProperties == null || hiddenProperties.Length == 0)
            {
                return;
            }

            if (RoleBasedHidingHelper.IsUserInAdminGroup(backOfficeSecurityAccessor, config.Value))
            {
                return;
            }

            var contentTypeAlias = notification.Content.ContentTypeAlias;

            foreach (var variant in notification.Content.Variants)
            {
                foreach (var tab in variant.Tabs)
                {
                    if (tab.Properties == null)
                    {
                        continue;
                    }

                    var propertiesToKeep = tab.Properties
                        .Where(prop => !RoleBasedHidingHelper.ShouldHideProperty(contentTypeAlias, prop.Alias, hiddenProperties))
                        .ToList();

                    tab.Properties = propertiesToKeep;
                }
            }
        }
    }
}
