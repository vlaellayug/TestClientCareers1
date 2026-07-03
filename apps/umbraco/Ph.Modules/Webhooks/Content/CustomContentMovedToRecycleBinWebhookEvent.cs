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
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Webhooks;
using static Umbraco.Cms.Core.Constants.Conventions;

namespace Ph.Modules.Webhooks.Content
{
    /// <summary>
    /// Custom webhook event that fires when content is moved to the recycle bin in Umbraco.
    /// Builds routes by manually traversing the content tree and restoring original path via relations.
    /// </summary>
    [WebhookEvent("Content Moved To Recycle Bin (HD)", Constants.WebhookEvents.Types.Content)]
    public class CustomContentMovedToRecycleBinWebhookEvent : CustomContentWebhookEventBase<ContentMovedToRecycleBinNotification, IContent>
    {
        private readonly IContentService contentService;
        private readonly IShortStringHelper shortStringHelper;
        private readonly UrlSegmentProviderCollection urlSegmentProviders;

        public CustomContentMovedToRecycleBinWebhookEvent(
            IWebhookFiringService webhookFiringService,
            IWebhookService webhookService,
            IOptionsMonitor<WebhookSettings> webhookSettings,
            IServerRoleAccessor serverRoleAccessor,
            IRelationService relationService,
            IContentService contentService,
            IShortStringHelper shortStringHelper,
            UrlSegmentProviderCollection urlSegmentProviders,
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
            this.contentService = contentService;
            this.shortStringHelper = shortStringHelper;
            this.urlSegmentProviders = urlSegmentProviders;
        }

        public override string Alias => Constants.WebhookEvents.Aliases.ContentMovedToRecycleBin;

        protected override IEnumerable<IContent> GetEntitiesFromNotification(ContentMovedToRecycleBinNotification notification)
            => notification.MoveInfoCollection.Select(x => x.Entity);

        /// <summary>
        /// Overrides ancestor lookup because once content is in the recycle bin, entity.Path becomes
        /// "[-1, -20, entityId]" and the original ancestor chain is lost. BuildAncestorChain reconstructs
        /// the original ancestors via the "RelateParentDocumentOnDelete" relation.
        /// </summary>
        protected override IEnumerable<int> GetAncestorIdsDeepestFirst(IContentBase entity)
        {
            if (entity is not IContent content)
            {
                return base.GetAncestorIdsDeepestFirst(entity);
            }

            // BuildAncestorChain returns root-first INCLUDING the entity itself.
            // Drop the entity (last element) and reverse to get deepest-first ancestors.
            var chain = BuildAncestorChain(content);
            var ancestorIds = new List<int>(Math.Max(0, chain.Count - 1));
            for (var i = chain.Count - 2; i >= 0; i--)
            {
                ancestorIds.Add(chain[i].Id);
            }
            return ancestorIds;
        }

        protected override object? ConvertEntityToRequestPayload(IContent entity)
        {
            // Only build routes for content that was published (has a URL to invalidate)
            var routes = entity.Published
                ? BuildRoutesForTrashedEntity(entity).ToList()
                : [];

            var payload = new WebhookContentPayload
            {
                Name = entity.Name ?? string.Empty,
                Id = entity.Key,
                ContentType = entity.ContentType?.Alias ?? string.Empty,
                Routes = routes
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
        /// Builds routes for trashed content by manually traversing the content tree for all cultures.
        /// </summary>
        private IEnumerable<WebhookRoute> BuildRoutesForTrashedEntity(IContent entity)
        {
            var cultures = entity.PublishedCultures.ToList();

            // If no cultures (invariant content), build single route with null culture
            if (cultures.Count == 0)
            {
                var route = BuildRouteFromEntityManually(entity, null);
                if (route != null)
                {
                    yield return route;
                }
                yield break;
            }

            foreach (var culture in cultures)
            {
                var route = BuildRouteFromEntityManually(entity, culture);
                if (route != null)
                {
                    yield return route;
                }
            }
        }

        /// <summary>
        /// Builds a WebhookRoute by manually traversing the content tree.
        /// Used for trashed content where GetRouteById doesn't work.
        /// </summary>
        private WebhookRoute? BuildRouteFromEntityManually(IContent content, string? culture)
        {
            // Build the ancestor chain by traversing up, resolving trashed parents to their original parents
            var ancestors = BuildAncestorChain(content);

            // The first ancestor is the root site node
            int? rootContentId = ancestors.Count > 0 ? ancestors[0].Id : null;

            // Build path segments from ancestors (excluding the root site node)
            var pathSegments = new List<string>();
            for (var i = 1; i < ancestors.Count; i++)
            {
                var segment = GetUrlSegment(ancestors[i], culture);
                if (!string.IsNullOrEmpty(segment))
                {
                    pathSegments.Add(segment);
                }
            }

            // Build path with leading slash
            var path = "/" + string.Join("/", pathSegments);

            // Prepend domain name if configured in Culture and Hostnames
            if (rootContentId.HasValue)
            {
                var domainName = GetDomainNameForCulture(rootContentId.Value, culture);
                if (!string.IsNullOrEmpty(domainName))
                {
                    path = domainName.TrimEnd('/') + path;
                }
            }

            return new WebhookRoute
            {
                Path = path,
                Culture = culture?.ToLowerInvariant()
            };
        }

        /// <summary>
        /// Builds the ancestor chain for a content item, resolving trashed items to their original parents.
        /// Returns a list starting from the root site node down to the content itself.
        /// </summary>
        private List<IContent> BuildAncestorChain(IContent content)
        {
            const int maxDepth = 100; // Safety limit to prevent infinite loops
            var ancestors = new List<IContent>();
            var current = content;
            var depth = 0;

            while (current != null && depth < maxDepth)
            {
                ancestors.Add(current);

                // Get the parent - resolve to original parent if current is direct child of recycle bin
                var parentId = GetOriginalParentId(current);

                if (parentId <= 0)
                {
                    // Reached the root
                    break;
                }

                current = this.contentService.GetById(parentId);
                depth++;
            }

            // Reverse so root is first, content is last
            ancestors.Reverse();
            return ancestors;
        }

        /// <summary>
        /// Gets the original parent ID for a content item.
        /// If the content is trashed and is a direct child of recycle bin, returns the original parent from relation.
        /// Otherwise returns the current ParentId.
        /// </summary>
        private int GetOriginalParentId(IContent content)
        {
            // If content is a direct child of recycle bin, look up original parent from relation
            if (content.ParentId == Umbraco.Cms.Core.Constants.System.RecycleBinContent)
            {
                var originalParentRelation = this.relationService
                    .GetByChildId(content.Id)
                    .FirstOrDefault(r => r.RelationType.Alias == RelationTypes.RelateParentDocumentOnDeleteAlias);

                if (originalParentRelation != null)
                {
                    return originalParentRelation.ParentId;
                }
            }

            return content.ParentId;
        }

        /// <summary>
        /// Gets the URL segment for a content item using the URL segment providers.
        /// </summary>
        private string? GetUrlSegment(IContent content, string? culture)
        {
            // Get culture-specific name if available
            var name = !string.IsNullOrEmpty(culture)
                ? content.GetCultureName(culture) ?? content.Name
                : content.Name;

            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            // Use the URL segment providers to get the proper segment
            return content.GetUrlSegment(this.shortStringHelper, this.urlSegmentProviders, culture)
                ?? name.ToUrlSegment(this.shortStringHelper);
        }
    }
}
