using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Notification handler that modifies the content tree rendering to hide application form related nodes
    /// We hide all but the configured node when the feature is enabled, and all nodes when disabled
    /// </summary>
    public sealed class ApplicationTreeRenderingNotification : INotificationHandler<TreeNodesRenderingNotification>
    {
        private static readonly IReadOnlyDictionary<ApplicationFormProvider, string> ProviderPrefixes = new Dictionary<ApplicationFormProvider, string>
        {
            [ApplicationFormProvider.Workday] = "workday",
            [ApplicationFormProvider.Greenhouse] = "greenhouse",
            [ApplicationFormProvider.SuccessFactors] = "successFactors",
            [ApplicationFormProvider.FakeAts] = "mock",
            [ApplicationFormProvider.Ashby] = "asby",
            [ApplicationFormProvider.Icims] = "icims",
        };

        private readonly IOptions<FeaturesConfig> features;

        public ApplicationTreeRenderingNotification(IOptions<FeaturesConfig> features)
        {
            this.features = features;
        }


        /// <summary>
        /// Attempts to hide the application form related nodes from the content tree when application feature is disabled
        /// </summary>
        /// <param name="notification">The tree rendering notification</param>
        /// <remarks>
        /// The node alias isn't populated in the event so we have to jump through some hoops to get it from the AdditionalData dictionary...
        /// </remarks>
        public void Handle(TreeNodesRenderingNotification notification)
        {
            if (!notification.TreeAlias.Equals(Constants.Trees.Content))
                return;

            var appFormsEnabled = features.Value.ApplicationForms;
            var selectedProvider = features.Value.ApplicationFormProvider;

            // Decide which prefixes to remove:
            // - If enabled, remove all *other* providers
            // - If disabled, remove *all* providers
            var toRemovePrefixes = appFormsEnabled
                ? ProviderPrefixes
                    .Where(kv => kv.Key != selectedProvider)
                    .Select(kv => kv.Value)
                : ProviderPrefixes.Values;

            // removal
            notification.Nodes.RemoveAll(node =>
            {
                if (!node.AdditionalData.TryGetValue("contentType", out var ct))
                    return false;

                var asString = ct?.ToString();
                return toRemovePrefixes.Any(prefix => asString?.StartsWith(prefix, StringComparison.InvariantCultureIgnoreCase) == true);
            });
        }
    }
}
