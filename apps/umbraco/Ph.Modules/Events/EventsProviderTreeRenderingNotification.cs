using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Ph.Modules.Events.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Ph.Modules.Events
{
    /// <summary>
    /// Notification handler for Umbraco tree rendering that controls visibility of event content types
    /// based on the active provider.
    /// </summary>
    /// <remarks>
    /// When a provider is active, content types from other (inactive) providers are hidden from the content tree.
    /// For example, when Provider is "Umbraco", Beamery's tree aliases are hidden and vice versa.
    /// </remarks>
    public class EventsProviderTreeRenderingNotification : INotificationHandler<TreeNodesRenderingNotification>
    {
        private readonly IOptions<EventsConfig> eventsConfig;
        private readonly IHostEnvironment hostEnvironment;

        public EventsProviderTreeRenderingNotification(
            IOptions<EventsConfig> eventsConfig,
            IHostEnvironment hostEnvironment)
        {
            this.eventsConfig = eventsConfig;
            this.hostEnvironment = hostEnvironment;
        }

        /// <summary>
        /// Handles tree rendering by hiding content types from inactive providers.
        /// </summary>
        /// <param name="notification">The tree rendering notification</param>
        public void Handle(TreeNodesRenderingNotification notification)
        {
            // In development mode (non-production environments), show all provider content types
            if (this.eventsConfig.Value.DevelopmentMode && !this.hostEnvironment.IsProduction())
            {
                return;
            }

            if (!notification.TreeAlias.Equals(Constants.Trees.Content))
            {
                return;
            }

            // Get all tree aliases from inactive providers
            var inactiveTreeAliases = this.eventsConfig.Value
                .GetInactiveProviderConfigs()
                .SelectMany(c => c.TreeAliases)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (inactiveTreeAliases.Count == 0)
            {
                return;
            }

            notification.Nodes.RemoveAll(node =>
                node.AdditionalData.TryGetValue("contentType", out var contentType) &&
                contentType != null &&
                inactiveTreeAliases.Contains(contentType.ToString()!));
        }
    }
}
