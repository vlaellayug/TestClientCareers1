using Microsoft.Extensions.Options;
using Ph.Modules.Webhooks.Content.Models;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Webhooks;
using static Umbraco.Cms.Core.Constants.Conventions;

namespace Ph.Modules.Webhooks.Content
{
    /// <summary>
    /// Abstract base class for custom webhook events that handle content notifications.
    /// Provides shared functionality for building content references and getting related node IDs.
    /// </summary>
    public abstract class CustomContentWebhookEventBase<TNotification, TEntity> : WebhookEventContentBase<TNotification, TEntity>
        where TNotification : INotification
        where TEntity : IContentBase
    {
        /// <summary>
        /// Maps a child content type alias to ancestor listing aliases that should also be invalidated
        /// when the child is published, unpublished, moved or recycled. These ancestors aggregate
        /// children via Descendants/Children queries and have no formal "Related Document" relation,
        /// so they would otherwise be missed by the standard ReferencedBy lookup.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string[]> DynamicListingDependencies =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                { "blogPost", new[] { "blog", "blogCategory" } },
                { "team", new[] { "teamListing" } },
                { "location", new[] { "locationListing" } },
                { "blogAuthor", new[] { "blogAuthorsFolder" } }
            };

        protected readonly IRelationService relationService;
        protected readonly IApiContentRouteBuilder apiContentRouteBuilder;
        protected readonly IVariationContextAccessor variationContextAccessor;
        protected readonly IPublishedSnapshotAccessor publishedSnapshotAccessor;
        protected readonly IDomainService domainService;

        protected CustomContentWebhookEventBase(
            IWebhookFiringService webhookFiringService,
            IWebhookService webhookService,
            IOptionsMonitor<WebhookSettings> webhookSettings,
            IServerRoleAccessor serverRoleAccessor,
            IRelationService relationService,
            IApiContentRouteBuilder apiContentRouteBuilder,
            IVariationContextAccessor variationContextAccessor,
            IPublishedSnapshotAccessor publishedSnapshotAccessor,
            IDomainService domainService) : base(webhookFiringService, webhookService, webhookSettings, serverRoleAccessor)
        {
            this.relationService = relationService;
            this.apiContentRouteBuilder = apiContentRouteBuilder;
            this.variationContextAccessor = variationContextAccessor;
            this.publishedSnapshotAccessor = publishedSnapshotAccessor;
            this.domainService = domainService;
        }

        /// <summary>
        /// Builds a WebhookContentReference for a related content item with a specific culture.
        /// </summary>
        protected WebhookContentReference? BuildContentReference(int contentId, IPublishedContentCache contentCache, string? culture)
        {
            var publishedContent = contentCache.GetById(contentId);
            if (publishedContent is null)
            {
                return null;
            }

            var apiRoute = this.apiContentRouteBuilder.Build(publishedContent, culture);

            return new WebhookContentReference
            {
                Name = publishedContent.Name ?? string.Empty,
                Id = publishedContent.Key,
                ContentType = publishedContent.ContentType.Alias,
                Routes = apiRoute != null
                    ? [new WebhookRoute { Path = apiRoute.Path, Culture = culture?.ToLowerInvariant() }]
                    : []
            };
        }

        /// <summary>
        /// Builds a WebhookContentReference for a related content item with routes for all cultures.
        /// </summary>
        protected WebhookContentReference? BuildContentReferenceAllCultures(int contentId, IPublishedContentCache contentCache)
        {
            var publishedContent = contentCache.GetById(contentId);
            if (publishedContent is null)
            {
                return null;
            }

            var cultures = publishedContent.Cultures?.Keys.ToList() ?? [];
            var routes = cultures
                .Select(culture => (culture, apiRoute: this.apiContentRouteBuilder.Build(publishedContent, culture)))
                .Where(x => x.apiRoute != null)
                .Select(x => new WebhookRoute
                {
                    Path = x.apiRoute!.Path,
                    Culture = x.culture?.ToLowerInvariant()
                })
                .ToList();

            return new WebhookContentReference
            {
                Name = publishedContent.Name ?? string.Empty,
                Id = publishedContent.Key,
                ContentType = publishedContent.ContentType.Alias,
                Routes = routes
            };
        }

        /// <summary>
        /// Gets the node IDs of content that reference the specified node via "Related Document" relation type.
        /// </summary>
        /// <param name="nodeId">The ID of the content node to check.</param>
        /// <returns>A distinct list of referencing node IDs.</returns>
        protected IEnumerable<int> GetRelatedNodeIds(int nodeId)
        {
            var effectedIds = new List<int>() { nodeId };

            var relatedIds = new List<int>();

            foreach (var effectedId in effectedIds)
            {
                var relationshipType = RelationTypes.RelatedDocumentAlias;

                var references = this.relationService.GetByChildId(effectedId).Where(x => x.RelationType.Alias == relationshipType);

                relatedIds.AddRange(references.Select(x => x.ParentId)
                    .Append(effectedId));
            }

            return relatedIds.Distinct().Where(id => id != nodeId);
        }

        /// <summary>
        /// Returns the ancestor IDs of the given entity, ordered deepest-first (closest to entity first, root last),
        /// excluding the entity's own ID. Default implementation parses the entity's Path property, which works
        /// for live (published / unpublished / moved) content. Event types where the entity's Path no longer reflects
        /// its original location (e.g. recycle bin) should override this to reconstruct the original ancestor chain.
        /// </summary>
        protected virtual IEnumerable<int> GetAncestorIdsDeepestFirst(IContentBase entity)
            => ParseAncestorIdsDeepestFirst(entity.Path, entity.Id);

        /// <summary>
        /// Parses an Umbraco path string ("-1,1234,5678") into a deepest-first ancestor ID sequence,
        /// excluding the supplied self ID and any non-positive IDs (e.g. root "-1").
        /// </summary>
        protected static IEnumerable<int> ParseAncestorIdsDeepestFirst(string path, int selfId)
        {
            if (string.IsNullOrEmpty(path))
            {
                return [];
            }

            return path
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => int.TryParse(p, out var id) ? id : 0)
                .Where(id => id > 0 && id != selfId)
                .Reverse();
        }

        /// <summary>
        /// Returns one or more ancestor ID chains to scan for dynamic listing ancestors.
        /// Default yields the single chain derived from <see cref="GetAncestorIdsDeepestFirst"/>.
        /// Events whose entity has multiple relevant locations (e.g. <see cref="ContentMovedNotification"/>,
        /// where both the new and original parent chains can host listing pages) should override this
        /// to yield one chain per location so each gets its own first-match-per-alias pass.
        /// </summary>
        protected virtual IEnumerable<IEnumerable<int>> GetAncestorIdChainsForListingLookup(IContentBase entity)
        {
            yield return GetAncestorIdsDeepestFirst(entity);
        }

        /// <summary>
        /// Appends ancestor "listing" content references to <paramref name="referencedBy"/> for content types
        /// configured in <see cref="DynamicListingDependencies"/>. This ensures cache invalidation reaches
        /// listing pages that aggregate children dynamically (e.g. the blog listing) and therefore have no
        /// formal Related Document relation back to the changed item.
        /// </summary>
        /// <param name="entity">The content entity being published/unpublished/moved/recycled.</param>
        /// <param name="contentCache">The published content cache used to resolve ancestors.</param>
        /// <param name="referencedBy">The list to append matching ancestor references to (deduped by Id).</param>
        /// <param name="culture">The culture for route building (single-culture event types).</param>
        /// <param name="allCultures">If true, build routes for all cultures of the ancestor; otherwise use <paramref name="culture"/>.</param>
        protected void AddDynamicListingAncestors(
            IContentBase entity,
            IPublishedContentCache contentCache,
            List<WebhookContentReference> referencedBy,
            string? culture,
            bool allCultures)
        {
            if (!DynamicListingDependencies.TryGetValue(entity.ContentType.Alias, out var ancestorAliases))
            {
                return;
            }

            // Walk each ancestor chain independently. Most events supply a single chain; move events
            // supply two (new and original) so listings under both the new and former parent get
            // invalidated. Per-chain "first match wins per alias" preserves the previous semantics,
            // and the referencedBy dedupe by Id keeps shared ancestors (e.g. the same root listing)
            // from being appended twice.
            foreach (var ancestorIds in GetAncestorIdChainsForListingLookup(entity))
            {
                var remainingAliases = new HashSet<string>(ancestorAliases, StringComparer.OrdinalIgnoreCase);

                foreach (var ancestorId in ancestorIds)
                {
                    if (remainingAliases.Count == 0)
                    {
                        break;
                    }

                    var ancestor = contentCache.GetById(ancestorId);
                    if (ancestor == null || !remainingAliases.Remove(ancestor.ContentType.Alias))
                    {
                        continue;
                    }

                    if (referencedBy.Any(r => r.Id == ancestor.Key))
                    {
                        continue;
                    }

                    var reference = allCultures
                        ? BuildContentReferenceAllCultures(ancestorId, contentCache)
                        : BuildContentReference(ancestorId, contentCache, culture);

                    if (reference != null)
                    {
                        referencedBy.Add(reference);
                    }
                }
            }
        }

        /// <summary>
        /// Gets the domain name from Culture and Hostnames settings for the given root content and culture.
        /// Returns null if no domain is configured.
        /// </summary>
        /// <param name="rootContentId">The ID of the root content node.</param>
        /// <param name="culture">The culture code to match (e.g., "en-US").</param>
        /// <returns>The domain name (e.g., "example.com" or "/en"), or null if not configured.</returns>
        protected string? GetDomainNameForCulture(int rootContentId, string? culture)
        {
            var domains = this.domainService.GetAssignedDomains(rootContentId, false);
            if (domains == null || !domains.Any())
            {
                return null;
            }

            // Find domain matching the culture by LanguageIsoCode
            var matchingDomain = domains.FirstOrDefault(d =>
                string.Equals(d.LanguageIsoCode, culture, StringComparison.OrdinalIgnoreCase));

            return matchingDomain?.DomainName;
        }
    }
}
