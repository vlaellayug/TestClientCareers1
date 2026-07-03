using Examine;
using Examine.Lucene.Providers;
using Examine.Lucene.Search;
using Examine.Search;
using Ph.BasePackage.Core;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Infrastructure.Examine;

namespace Ph.ContentApi.Services.Search
{
    /// <summary>
    /// Service for building and executing Examine search queries with filtering and sorting capabilities.
    /// </summary>
    public class SearchQueryBuilder : ISearchQueryBuilder
    {
        private readonly IExamineManager examineManager;
        private readonly IPublishedSnapshotAccessor publishedSnapshotAccessor;
        private readonly IRequestRoutingService requestRoutingService;
        private readonly IRequestPreviewService requestPreviewService;

        public SearchQueryBuilder(IExamineManager examineManager, IPublishedSnapshotAccessor publishedSnapshotAccessor, IRequestRoutingService requestRoutingService, IRequestPreviewService requestPreviewService)
        {
            this.examineManager = examineManager ?? throw new ArgumentNullException(nameof(examineManager));
            this.publishedSnapshotAccessor = publishedSnapshotAccessor;
            this.requestRoutingService = requestRoutingService;
            this.requestPreviewService = requestPreviewService;
        }

        /// <summary>
        /// Builds an Examine query with the specified filters and sorts.
        /// </summary>
        public ISearchResults ExecuteQuery(
            (string type, string value)? fetch,
            IEnumerable<(string field, string value)> filters,
            IEnumerable<(string field, bool ascending)> sorts,
            string? culture,
            int skip,
            int take)
        {
            if (!this.examineManager.TryGetIndex(PhConstants.Search.ExternalIndex, out var index))
            {
                throw new InvalidOperationException($"Could not find index: {PhConstants.Search.ExternalIndex}");
            }

            var searcher = index.Searcher as BaseLuceneSearcher
                ?? throw new InvalidOperationException($"Index searcher must be of type {nameof(BaseLuceneSearcher)}.");

            IQuery query = searcher.CreateQuery(
                IndexTypes.Content,
                BooleanOperation.And,
                searcher.LuceneAnalyzer,
                new LuceneSearchOptions { AllowLeadingWildcard = true });

            IBooleanOperation? queryOperation = query.Field("__IndexType", "content");

            if (fetch.HasValue)
            {
                (string examineField, string[] examineValue) = MapFetchFieldToExaineField(fetch.Value.type, fetch.Value.value);
                queryOperation.And().GroupedOr([examineField], examineValue);
            }

            // Apply publish culture
            if (!string.IsNullOrEmpty(culture))
            {
                queryOperation.And().Field(AppendCulture("__Published", culture), "y");
            }

            // Apply filters
            foreach (var (field, value) in filters)
            {
                var examineField = MapFilterFieldToExamineField(field, culture);
                queryOperation.And().Field(examineField, value);
            }

            // Apply sorting
            foreach (var (field, ascending) in sorts)
            {
                var (examineField, sortType) = MapSortFieldToExamineField(field, culture);
                if (ascending)
                {
                    queryOperation.OrderBy(new SortableField(examineField, sortType));
                }
                else
                {
                    queryOperation.OrderByDescending(new SortableField(examineField, sortType));
                }
            }

            if (!string.IsNullOrEmpty(culture))
            {

            }

            return queryOperation
                .SelectField(SearchConstants.IdFieldName)
                .Execute(QueryOptions.SkipTake(skip, take));
        }

        private (string examineField, string[] examineValues) MapFetchFieldToExaineField(string type, string value)
        {
            var id = GetGuidFromQuery(value);
            if (id == null)
            {
                return (type, [value]);
            }
            
            return type switch
            {
                SearchConstants.FetchTypes.Ancestors => ("__Key", GetAncestorIds(id.Value)),
                SearchConstants.FetchTypes.Children => ("_parentId", [id.GetValueOrDefault().ToString()]),
                SearchConstants.FetchTypes.Descendants => ("_ancestorIds", [id.GetValueOrDefault().ToString()]),
                _ => (type, [value])
            };
            
            
        }

        private string[] GetAncestorIds(Guid id)
        {
            IPublishedContentCache contentCache = this.publishedSnapshotAccessor.GetRequiredPublishedSnapshot()?.Content
                                         ?? throw new InvalidOperationException("Could not obtain the content cache");

            IPublishedContent? contentItem = contentCache.GetById(this.requestPreviewService.IsPreview(), id);

            var ancestorKeys = contentItem?.Ancestors().Select(a => a.Key.ToString("D")).ToArray();

            return ancestorKeys ?? [];
        }

        protected Guid? GetGuidFromQuery(string queryStringValue)
        {
            if (queryStringValue.IsNullOrWhiteSpace())
            {
                return null;
            }

            if (Guid.TryParse(queryStringValue, out Guid id))
            {
                return id;
            }

            IPublishedSnapshot publishedSnapshot = this.publishedSnapshotAccessor.GetRequiredPublishedSnapshot();

            // Check if the passed value is a path of a content item
            var contentRoute = this.requestRoutingService.GetContentRoute(queryStringValue);
            IPublishedContent? contentItem = publishedSnapshot.Content?.GetByRoute(contentRoute);

            return contentItem?.Key;
        }

        /// <summary>
        /// Maps API filter field names to Examine field names.
        /// </summary>
        private static string MapFilterFieldToExamineField(string field, string? culture)
        {
            return field switch
            {
                SearchConstants.FilterFields.ContentType => "__NodeTypeAlias",
                SearchConstants.FilterFields.Name => AppendCulture("nodeName", culture),
                _ => field
            };
        }

        private static string AppendCulture(string v, string? culture)
        {
            if (string.IsNullOrEmpty(culture))
                return v;

            return $"{v}_{culture.ToLower()}";
        }

        /// <summary>
        /// Maps API sort field names to Examine field names and sort types.
        /// </summary>
        private static (string field, SortType sortType) MapSortFieldToExamineField(string field, string? culture)
        {
            return field switch
            {
                SearchConstants.SortFields.Name => (AppendCulture("nodeName", culture), SortType.String),
                SearchConstants.SortFields.CreateDate => ("createDate", SortType.Long),
                SearchConstants.SortFields.UpdateDate => ("updateDate", SortType.Long),
                _ => (field, SortType.String)
            };
        }
    }
}