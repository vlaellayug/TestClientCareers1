using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Ph.Recognitions.Composers
{
    /// <summary>
    /// Notification when an Umbraco tree renders
    /// </summary>
    public class RecognitionsTreeRenderingNotification : INotificationHandler<TreeNodesRenderingNotification>
    {
        private readonly IOptions<FeaturesConfig> featureConfig;

        public RecognitionsTreeRenderingNotification(IOptions<FeaturesConfig> featureConfig)
        {
            this.featureConfig = featureConfig;
        }

        /// <summary>
        /// Attempts to hide the recognitions settings from the content tree when recognitions feature is disabled
        /// </summary>
        /// <param name="notification">The tree rendering notification</param>
        /// <remarks>
        /// The node alias isn't populated in the event so we have to jump through some hoops to get it from the AdditionalData dictionary...
        /// </remarks>
        public void Handle(TreeNodesRenderingNotification notification)
        {
            if (!featureConfig.Value.Recognitions && notification.TreeAlias.Equals(Constants.Trees.Content))
            {
                notification.Nodes.RemoveAll(node => node.AdditionalData.TryGetValue("contentType", out var contentType) && (contentType?.ToString()?.StartsWith("recognitions") ?? false));
            }
        }
    }
}
