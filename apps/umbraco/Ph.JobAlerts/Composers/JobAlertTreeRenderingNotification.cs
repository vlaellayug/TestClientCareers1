using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Ph.JobAlerts.Composers
{
    /// <summary>
    /// Notification when an Umbraco tree renders
    /// </summary>
    public class JobAlertTreeRenderingNotification : INotificationHandler<TreeNodesRenderingNotification>
    {
        private readonly IOptions<FeaturesConfig> featureConfig;

        public JobAlertTreeRenderingNotification(IOptions<FeaturesConfig> featureConfig)
        {
            this.featureConfig = featureConfig;
        }

        /// <summary>
        /// Attempts to hide the job alert related nodes from the content tree when job alerts feature is disabled
        /// </summary>
        /// <param name="notification">The tree rendering notification</param>
        /// <remarks>
        /// The node alias isn't populated in the event so we have to jump through some hoops to get it from the AdditionalData dictionary...
        /// </remarks>
        public void Handle(TreeNodesRenderingNotification notification)
        {
            if (!this.featureConfig.Value.JobAlerts && notification.TreeAlias.Equals(Constants.Trees.Content))
            {
                notification.Nodes.RemoveAll(node => node.AdditionalData.TryGetValue("contentType", out var contentType)  && (contentType?.ToString()?.StartsWith("jobAlert") ?? false));
            }
        }
    }
}
