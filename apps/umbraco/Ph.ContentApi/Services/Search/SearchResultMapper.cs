using Examine;
using Microsoft.Extensions.Logging;
using Ph.ContentApi.Auth.Services;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Api.Common.ViewModels.Pagination;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common;

namespace Ph.ContentApi.Services.Search
{
    /// <summary>
    /// Service for mapping search results to API content models.
    /// </summary>
    public class SearchResultMapper : ISearchResultMapper
    {
        private readonly IUmbracoHelperAccessor umbracoHelperAccessor;
        private readonly IContentJsonSerializationService contentJsonSerializationService;
        private readonly ILogger<SearchResultMapper> logger;

        public SearchResultMapper(
            IUmbracoHelperAccessor umbracoHelperAccessor,
            IContentJsonSerializationService contentJsonSerializationService,
            ILogger<SearchResultMapper> logger)
        {
            this.umbracoHelperAccessor = umbracoHelperAccessor ?? throw new ArgumentNullException(nameof(umbracoHelperAccessor));
            this.contentJsonSerializationService = contentJsonSerializationService ?? throw new ArgumentNullException(nameof(contentJsonSerializationService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public async Task<PagedViewModel<ApiContent>> MapToApiContentAsync(
            ISearchResults searchResults,
            int skip,
            int take)
        {
            if (searchResults.TotalItemCount == 0)
            {
                return new PagedViewModel<ApiContent>
                {
                    Total = 0,
                    Items = Array.Empty<ApiContent>()
                };
            }

            if (!this.umbracoHelperAccessor.TryGetUmbracoHelper(out var umbracoHelper) || umbracoHelper == null)
            {
                throw new InvalidOperationException("Unable to access Umbraco helper");
            }

            var contentIds = ExtractContentIds(searchResults).ToArray();

            var apiContentItems = new List<ApiContent>();
            foreach (var guid in contentIds)
            {
                try
                {
                    var content = umbracoHelper.Content(guid);
                    if (content != null)
                    {
                        var model = await this.contentJsonSerializationService.SerializeToModelAsync(content);
                        apiContentItems.Add(model);
                    }
                }
                catch (Exception ex)
                {
                    this.logger.LogWarning(ex, "Failed to serialize content with ID {ContentId}", guid);
                }
            }

            return new PagedViewModel<ApiContent>
            {
                Total = searchResults.TotalItemCount,
                Items = apiContentItems.ToArray()
            };
        }

        /// <inheritdoc />
        public async Task<PagedViewModel<ApiContent>> MapToApiContentAsync(
            ISearchResults searchResults,
            int skip,
            int take,
            IContentApiMemberAccessService memberAccessService)
        {
            if (searchResults.TotalItemCount == 0)
            {
                return new PagedViewModel<ApiContent>
                {
                    Total = 0,
                    Items = Array.Empty<ApiContent>()
                };
            }

            if (!this.umbracoHelperAccessor.TryGetUmbracoHelper(out var umbracoHelper) || umbracoHelper == null)
            {
                throw new InvalidOperationException("Unable to access Umbraco helper");
            }

            var contentIds = ExtractContentIds(searchResults).ToArray();

            // Get all content items first
            var contentItems = new List<Umbraco.Cms.Core.Models.PublishedContent.IPublishedContent>();
            foreach (var guid in contentIds)
            {
                try
                {
                    var content = umbracoHelper.Content(guid);
                    if (content != null)
                    {
                        contentItems.Add(content);
                    }
                }
                catch (Exception ex)
                {
                    this.logger.LogWarning(ex, "Failed to get content with ID {ContentId}", guid);
                }
            }

            // Filter by member access if enabled
            var accessibleContent = memberAccessService.IsEnabled
                ? await memberAccessService.FilterAccessibleContentAsync(contentItems)
                : contentItems;

            // Serialize accessible content
            var apiContentItems = new List<ApiContent>();
            foreach (var content in accessibleContent)
            {
                try
                {
                    var model = await this.contentJsonSerializationService.SerializeToModelAsync(content);
                    apiContentItems.Add(model);
                }
                catch (Exception ex)
                {
                    this.logger.LogWarning(ex, "Failed to serialize content with ID {ContentId}", content.Key);
                }
            }

            return new PagedViewModel<ApiContent>
            {
                // Note: Total may differ from items count due to access filtering
                Total = searchResults.TotalItemCount,
                Items = apiContentItems.ToArray()
            };
        }

        /// <inheritdoc />
        public IEnumerable<Guid> ExtractContentIds(ISearchResults searchResults)
        {
            return searchResults
                .Where(r => r.Values.ContainsKey(SearchConstants.IdFieldName))
                .Select(r =>
                {
                    if (Guid.TryParse(r.Values[SearchConstants.IdFieldName], out var guid))
                    {
                        return (Guid?)guid;
                    }

                    this.logger.LogWarning("Invalid GUID format in search result: {Value}", r.Values[SearchConstants.IdFieldName]);
                    return null;
                })
                .Where(g => g.HasValue)
                .Select(g => g!.Value)
                .ToArray();
        }
    }
}
