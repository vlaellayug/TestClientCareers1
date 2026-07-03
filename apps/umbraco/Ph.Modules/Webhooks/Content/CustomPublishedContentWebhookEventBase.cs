using Microsoft.Extensions.Options;
using Ph.Modules.HeadlessPreview.Extensions;
using Ph.Modules.Webhooks.Content.Models;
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

namespace Ph.Modules.Webhooks.Content
{
    /// <summary>
    /// Base class for custom webhook events triggered by published content notifications.
    /// Uses IApiContentRouteBuilder to build routes from published content cache.
    /// </summary>
    public abstract class CustomPublishedContentWebhookEventBase<TNotification, TEntity> : CustomContentWebhookEventBase<TNotification, TEntity>
        where TNotification : INotification
        where TEntity : IContentBase
    {
        private readonly IPublishedUrlProvider publishedUrlProvider;
        private readonly IUmbracoContextFactory umbracoContextFactory;

        protected CustomPublishedContentWebhookEventBase(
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
            IDomainService domainService) : base(
                webhookFiringService,
                webhookService,
                webhookSettings,
                serverRoleAccessor,
                relationService,
                apiContentRouteBuilder,
                variationContextAccessor,
                publishedSnapshotAccessor,
                domainService)
        {
            this.publishedUrlProvider = publishedUrlProvider;
            this.umbracoContextFactory = umbracoContextFactory;
        }

        /// <summary>
        /// Converts a content entity into a webhook request payload, including related content.
        /// </summary>
        /// <param name="entity">The content entity to convert.</param>
        /// <returns>The serialized payload object or null if unavailable.</returns>
        protected override object? ConvertEntityToRequestPayload(TEntity entity)
        {
            var culture = variationContextAccessor.VariationContext?.Culture;
            string[] cultures = culture != null ? [culture] : [];

            var payload = new WebhookContentPayload
            {
                Name = entity.Name ?? string.Empty,
                Id = entity.Key,
                ContentType = entity.ContentType.Alias,
            };

            // Get published snapshot for route building and referenced content
            if (!publishedSnapshotAccessor.TryGetPublishedSnapshot(out IPublishedSnapshot? publishedSnapshot)
                || publishedSnapshot?.Content is null)
            {
                return payload;
            }

            var publishedContent = publishedSnapshot.Content.GetById(entity.Key);
            if (publishedContent == null)
            {
                return payload;
            }

            // Build routes for all cultures from published content
            payload.Routes = BuildRoutesForPublishedContent(publishedContent, cultures).ToList();

            // Build referenced by content
            var relatedIds = GetRelatedNodeIds(entity.Id);
            payload.ReferencedBy = relatedIds
                .Select(relatedId => BuildContentReference(relatedId, publishedSnapshot.Content, culture))
                .WhereNotNull()
                .ToList();

            // Append any "listing" ancestors (e.g. blog listing) that aggregate this content dynamically
            AddDynamicListingAncestors(entity, publishedSnapshot.Content, payload.ReferencedBy, culture, allCultures: false);

            return payload;
        }

        /// <summary>
        /// Builds routes for all cultures the published content is available in.
        /// </summary>
        /// <param name="publishedContent">The published content to build routes for.</param>
        /// <returns>A list of WebhookRoute objects, one per culture.</returns>
        private IEnumerable<WebhookRoute> BuildRoutesForPublishedContent(IPublishedContent publishedContent, string[] cultures)
        {
            if (cultures == null || cultures.Length == 0)
            {
                // Content is invariant (not multilingual) - return single route with no culture
                var route = BuildRouteFromPublishedContent(publishedContent, null);
                if (route != null)
                {
                    yield return route;
                }
                yield break;
            }

            // Build a route for each culture
            foreach (var culture in cultures)
            {
                var route = BuildRouteFromPublishedContent(publishedContent, culture);
                if (route != null)
                {
                    yield return route;
                }
            }
        }

        /// <summary>
        /// Builds a route for the given published content and culture.
        /// The path includes the domain prefix from Culture and Hostnames settings if configured.
        /// </summary>
        private WebhookRoute? BuildRouteFromPublishedContent(IPublishedContent publishedContent, string? culture)
        {
            var apiRoute = this.apiContentRouteBuilder.Build(publishedContent, culture);

            if (apiRoute != null)
            {
                return new WebhookRoute
                {
                    Path = apiRoute.Path,
                    Culture = culture?.ToLowerInvariant()
                };
            }

            // Get root content ID for domain lookup
            var rootContentId = publishedContent.Root()?.Id ?? publishedContent.Id;

            // Get the path - fallback for when unpublishing a single culture on a multi-culture page
            // (Umbraco incorrectly fires ContentPublished instead of ContentUnpublished in this case)
            var path = publishedContent.BuildPathForUnpublishedNode(this.umbracoContextFactory, culture);

            // Prepend domain name if configured in Culture and Hostnames
            var domainName = GetDomainNameForCulture(rootContentId, culture);
            if (!string.IsNullOrEmpty(domainName))
            {
                path = domainName.TrimEnd('/') + path.EnsureStartsWith('/');
            }

            return new WebhookRoute
            {
                Path = path,
                Culture = culture?.ToLowerInvariant()
            };
        }
    }
}
