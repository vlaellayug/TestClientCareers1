using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Core.Webhooks;

namespace Ph.Modules.Webhooks.Content
{
    /// <summary>
    /// Custom webhook event that fires when content is moved in Umbraco.
    /// Content is still published after move, so uses published cache for routes.
    /// </summary>
    [WebhookEvent("Content Moved (HD)", Constants.WebhookEvents.Types.Content)]
    public class CustomContentMovedWebhookEvent : CustomPublishedContentWebhookEventBase<ContentMovedNotification, IContent>
    {
        // The notification's MoveInfoCollection carries the pre-move OriginalPath alongside each entity,
        // but the entity exposed to ConvertEntityToRequestPayload only has its post-move Path. Capture the
        // OriginalPath per entity Id during notification fan-out and read it back when building listing
        // ancestors. AsyncLocal isolates this state per concurrent notification on the singleton event.
        private static readonly AsyncLocal<IReadOnlyDictionary<int, string>?> originalPathsByEntityId = new();

        public CustomContentMovedWebhookEvent(
            IWebhookFiringService webhookFiringService,
            IWebhookService webhookService,
            IOptionsMonitor<WebhookSettings> webhookSettings,
            IServerRoleAccessor serverRoleAccessor,
            IRelationService relationService,
            IApiContentRouteBuilder apiContentRouteBuilder,
            IVariationContextAccessor variationContextAccessor,
            IPublishedUrlProvider publishedUrlProvider,
            IUmbracoContextFactory umbracoContextFactory,
            IPublishedSnapshotAccessor publishedSnapshotAccessor,
            IDomainService domainService)
            : base(
                webhookFiringService,
                webhookService,
                webhookSettings,
                serverRoleAccessor,
                relationService,
                apiContentRouteBuilder,
                variationContextAccessor,
                publishedUrlProvider,
                umbracoContextFactory,
                publishedSnapshotAccessor,
                domainService)
        {
        }

        public override string Alias => Constants.WebhookEvents.Aliases.ContentMoved;

        protected override IEnumerable<IContent> GetEntitiesFromNotification(ContentMovedNotification notification)
        {
            originalPathsByEntityId.Value = notification.MoveInfoCollection
                .Where(x => x.Entity != null && !string.IsNullOrEmpty(x.OriginalPath))
                .GroupBy(x => x.Entity.Id)
                .ToDictionary(g => g.Key, g => g.First().OriginalPath);

            return notification.MoveInfoCollection.Select(x => x.Entity);
        }

        /// <summary>
        /// Yields two ancestor chains so dynamic listing invalidation reaches both ends of the move:
        /// the entity's current Path (new parent chain) and the captured pre-move OriginalPath
        /// (former parent chain). Without the second chain, a blogPost moved from category A to
        /// category B would leave category A's listing stale on the frontend.
        /// </summary>
        protected override IEnumerable<IEnumerable<int>> GetAncestorIdChainsForListingLookup(IContentBase entity)
        {
            yield return GetAncestorIdsDeepestFirst(entity);

            if (originalPathsByEntityId.Value != null
                && originalPathsByEntityId.Value.TryGetValue(entity.Id, out var originalPath))
            {
                yield return ParseAncestorIdsDeepestFirst(originalPath, entity.Id);
            }
        }
    }
}
