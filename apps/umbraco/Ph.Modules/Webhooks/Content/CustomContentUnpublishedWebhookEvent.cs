using Microsoft.Extensions.Options;
using Ph.Modules.Webhooks.Content.Models;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Webhooks;

namespace Ph.Modules.Webhooks.Content
{
    /// <summary>
    /// Custom webhook event that fires when content is unpublished in Umbraco.
    /// Builds routes using preview mode since content is no longer in published cache.
    /// Note: For multilingual sites, this event only triggers when all cultures have been unpublished.
    /// Unpublishing a single culture fires the Content Published webhook instead (Umbraco behavior).
    /// </summary>
    [WebhookEvent("Content Unpublished (HD)", Constants.WebhookEvents.Types.Content)]
    public class CustomContentUnpublishedWebhookEvent : CustomContentWebhookEventBase<ContentUnpublishedNotification, IContent>
    {
        public CustomContentUnpublishedWebhookEvent(
            IWebhookFiringService webhookFiringService,
            IWebhookService webhookService,
            IOptionsMonitor<WebhookSettings> webhookSettings,
            IServerRoleAccessor serverRoleAccessor,
            IRelationService relationService,
            IApiContentRouteBuilder apiContentRouteBuilder,
            IVariationContextAccessor variationContextAccessor,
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
                publishedSnapshotAccessor,
                domainService)
        {
        }

        public override string Alias => Constants.WebhookEvents.Aliases.ContentUnpublish;

        protected override IEnumerable<IContent> GetEntitiesFromNotification(ContentUnpublishedNotification notification)
            => notification.UnpublishedEntities;

        protected override object? ConvertEntityToRequestPayload(IContent entity)
        {
            var payload = new WebhookContentPayload
            {
                Name = entity.Name ?? string.Empty,
                Id = entity.Key,
                ContentType = entity.ContentType?.Alias ?? string.Empty,
                Routes = BuildRoutesForAllCultures(entity).ToList()
            };

            // Build referenced by content - these are still published and need to be revalidated
            if (publishedSnapshotAccessor.TryGetPublishedSnapshot(out IPublishedSnapshot? publishedSnapshot)
                && publishedSnapshot?.Content is not null)
            {
                var relatedIds = GetRelatedNodeIds(entity.Id);
                payload.ReferencedBy = relatedIds
                    .Select(relatedId => BuildContentReferenceAllCultures(relatedId, publishedSnapshot.Content))
                    .WhereNotNull()
                    .ToList();

                // Append any "listing" ancestors (e.g. blog listing) that aggregate this content dynamically
                AddDynamicListingAncestors(entity, publishedSnapshot.Content, payload.ReferencedBy, culture: null, allCultures: true);
            }

            return payload;
        }

        /// <summary>
        /// Builds routes for all cultures the content was published in using preview mode.
        /// </summary>
        private IEnumerable<WebhookRoute> BuildRoutesForAllCultures(IContent entity)
        {
            // Try to get route from cache using preview mode (includes unpublished content)
            if (!publishedSnapshotAccessor.TryGetPublishedSnapshot(out IPublishedSnapshot? publishedSnapshot)
                || publishedSnapshot?.Content is null)
            {
                yield break;
            }

            // Get root content ID for domain lookup from the entity's path
            var rootContentId = GetRootContentId(entity);

            // Get all cultures
            var cultures = entity.AvailableCultures.ToList();

            // If no cultures (invariant content), build single route with null culture
            if (cultures.Count == 0)
            {
                var route = BuildRouteForCulture(publishedSnapshot.Content, entity, rootContentId, null);
                if (route != null)
                {
                    yield return route;
                }
                yield break;
            }

            // Build route for each culture
            foreach (var culture in cultures)
            {
                var route = BuildRouteForCulture(publishedSnapshot.Content, entity, rootContentId, culture);
                if (route != null)
                {
                    yield return route;
                }
            }
        }

        /// <summary>
        /// Builds a route for the given culture using preview mode.
        /// </summary>
        private WebhookRoute? BuildRouteForCulture(IPublishedContentCache contentCache, IContent entity, int rootContentId, string? culture)
        {
            // GetRouteById returns format: "{domainId}/path" or just "/path"
            var route = contentCache.GetRouteById(true, entity.Id, culture);

            if (string.IsNullOrEmpty(route))
            {
                return null;
            }

            // Parse the route - strip domain ID prefix if present (format: "123/path" or just "/path")
            var path = ParseRouteToPath(route);

            // Prepend domain name if configured in Culture and Hostnames
            var domainName = GetDomainNameForCulture(rootContentId, culture);
            if (!string.IsNullOrEmpty(domainName))
            {
                path = domainName.TrimEnd('/') + path;
            }

            return new WebhookRoute
            {
                Path = path,
                Culture = culture?.ToLowerInvariant()
            };
        }

        /// <summary>
        /// Parses the route string from GetRouteById to extract just the path.
        /// GetRouteById returns format: "{domainId}/path" when domain is set, or just "/path".
        /// </summary>
        private static string ParseRouteToPath(string route)
        {
            // If route starts with a digit, it has a domain ID prefix (e.g., "123/path")
            // We need to strip the domain ID and keep just the path
            if (route.Length > 0 && char.IsDigit(route[0]))
            {
                var slashIndex = route.IndexOf('/');
                if (slashIndex > 0)
                {
                    return route.Substring(slashIndex);
                }
            }

            // Route is already just the path (e.g., "/path")
            return route;
        }

        /// <summary>
        /// Gets the root content ID from the content's path.
        /// </summary>
        private static int GetRootContentId(IContent content)
        {
            var ancestorIds = content.Path
                .Split(',')
                .Where(p => int.TryParse(p, out var id) && id > 0)
                .Select(int.Parse)
                .ToList();

            return ancestorIds.FirstOrDefault();
        }
    }
}
