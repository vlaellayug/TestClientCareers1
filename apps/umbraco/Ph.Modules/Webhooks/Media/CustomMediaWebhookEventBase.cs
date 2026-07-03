using Microsoft.Extensions.Options;
using Ph.Modules.Webhooks.Content.Models;
using Ph.Modules.Webhooks.Media.Models;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Webhooks;

namespace Ph.Modules.Webhooks.Media
{
    /// <summary>
    /// Base class for custom webhook events triggered by Umbraco media entity notifications.
    /// Builds structured webhook payloads including content pages that reference the media.
    /// </summary>
    public abstract class CustomMediaWebhookEventBase<TNotification> : WebhookEventContentBase<TNotification, IMedia>
        where TNotification : INotification
    {
        private readonly IRelationService relationService;
        private readonly IContentService contentService;
        private readonly IApiContentRouteBuilder apiContentRouteBuilder;
        private readonly IPublishedSnapshotAccessor publishedSnapshotAccessor;

        protected CustomMediaWebhookEventBase(
            IWebhookFiringService webhookFiringService,
            IWebhookService webhookService,
            IOptionsMonitor<WebhookSettings> webhookSettings,
            IServerRoleAccessor serverRoleAccessor,
            IRelationService relationService,
            IContentService contentService,
            IApiContentRouteBuilder apiContentRouteBuilder,
            IPublishedSnapshotAccessor publishedSnapshotAccessor) : base(webhookFiringService, webhookService, webhookSettings, serverRoleAccessor)
        {
            this.relationService = relationService;
            this.contentService = contentService;
            this.apiContentRouteBuilder = apiContentRouteBuilder;
            this.publishedSnapshotAccessor = publishedSnapshotAccessor;
        }

        /// <summary>
        /// Converts a media entity into a webhook request payload, including content pages that reference it.
        /// </summary>
        /// <param name="entity">The media entity to convert.</param>
        /// <returns>The serialized payload object.</returns>
        protected override object? ConvertEntityToRequestPayload(IMedia entity)
        {
            var payload = new WebhookMediaPayload
            {
                MediaId = entity.Id,
                MediaKey = entity.Key,
                MediaType = entity.ContentType.Alias,
                Name = entity.Name ?? string.Empty,
                UpdatedAt = DateTime.UtcNow
            };

            if (publishedSnapshotAccessor.TryGetPublishedSnapshot(out IPublishedSnapshot? publishedSnapshot)
                && publishedSnapshot?.Content is not null)
            {
                payload.Pages = GetReferencingContentPages(entity.Id, publishedSnapshot).ToList();
            }

            return payload;
        }

        /// <summary>
        /// Gets the content pages that reference the specified media item via "Related Media" relation type.
        /// </summary>
        /// <param name="mediaId">The ID of the media item to check.</param>
        /// <param name="publishedSnapshot">The published snapshot for content lookups.</param>
        /// <returns>A list of referencing content page information.</returns>
        protected IEnumerable<WebhookContentReference> GetReferencingContentPages(int mediaId, IPublishedSnapshot publishedSnapshot)
        {
            var relations = relationService.GetByChildId(mediaId)
                .Where(r => r.RelationType.Alias == Constants.Conventions.RelationTypes.RelatedMediaAlias);

            var contentIds = relations.Select(r => r.ParentId).Distinct();

            foreach (var contentId in contentIds)
            {
                var content = contentService.GetById(contentId);
                if (content == null) continue;

                var publishedContent = publishedSnapshot.Content?.GetById(content.Id);
                if (publishedContent == null) continue;

                // Build routes for all available cultures
                var cultures = publishedContent.Cultures?.Keys.ToList() ?? [];
                var routes = new List<WebhookRoute>();

                foreach (var culture in cultures)
                {
                    var apiRoute = apiContentRouteBuilder.Build(publishedContent, culture);
                    if (apiRoute != null)
                    {
                        routes.Add(new WebhookRoute
                        {
                            Path = apiRoute.Path,
                            Culture = culture?.ToLowerInvariant()
                        });
                    }
                }

                yield return new WebhookContentReference
                {
                    Name = publishedContent.Name ?? string.Empty,
                    Id = content.Key,
                    ContentType = content.ContentType.Alias,
                    Routes = routes
                };
            }
        }
    }
}
