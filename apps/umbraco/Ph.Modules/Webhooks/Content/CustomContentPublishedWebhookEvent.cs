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
    /// Custom webhook event that fires when content is published in Umbraco.
    /// Excludes bulk publish operations (e.g., sort events) to prevent unnecessary webhook calls.
    /// </summary>
    [WebhookEvent("Content Published (HD)", Constants.WebhookEvents.Types.Content)]
    public class CustomContentPublishedWebhookEvent : CustomPublishedContentWebhookEventBase<ContentPublishedNotification, IContent>
    {
        public CustomContentPublishedWebhookEvent(
            IWebhookFiringService webhookFiringService,
            IWebhookService webhookService,
            IOptionsMonitor<WebhookSettings> webhookSettings,
            IServerRoleAccessor serverRoleAccessor,
            IRelationService relationService,
            IApiContentRouteBuilder apiContentRouteBuilder,
            IPublishedSnapshotAccessor publishedSnapshotAccessor,
            IPublishedUrlProvider publishedUrlProvider,
            IUmbracoContextFactory umbracoContextFactory,
            IVariationContextAccessor variationContextAccessor,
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

        /// <inheritdoc />
        public override string Alias => Constants.WebhookEvents.Aliases.ContentPublish;

        /// <inheritdoc />
        protected override IEnumerable<IContent> GetEntitiesFromNotification(ContentPublishedNotification notification)
            => notification.PublishedEntities;

        /// <summary>
        /// Determines whether the webhook should fire for this notification.
        /// Returns false for bulk operations (multiple entities) such as content sorting,
        /// since these don't represent actual content changes.
        /// </summary>
        public override bool ShouldFireWebhookForNotification(ContentPublishedNotification notificationObject)
        {
            var isBulkOperation = notificationObject.PublishedEntities.Count() > 1;
            if (isBulkOperation)
            {
                return false;
            }

            return base.ShouldFireWebhookForNotification(notificationObject);
        }
    }
}
