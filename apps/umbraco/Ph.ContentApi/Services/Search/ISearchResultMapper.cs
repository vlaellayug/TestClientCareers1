using Examine;
using Ph.ContentApi.Auth.Services;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Api.Common.ViewModels.Pagination;

namespace Ph.ContentApi.Services.Search
{
    /// <summary>
    /// Service for mapping search results to API content models.
    /// </summary>
    public interface ISearchResultMapper
    {
        /// <summary>
        /// Asynchronously maps search results to a paged collection of API content models.
        /// </summary>
        /// <param name="searchResults">Examine search results containing content IDs</param>
        /// <param name="skip">Number of items skipped for pagination</param>
        /// <param name="take">Number of items per page</param>
        /// <returns>Paged view model with API content items</returns>
        Task<PagedViewModel<ApiContent>> MapToApiContentAsync(
            ISearchResults searchResults,
            int skip,
            int take);

        /// <summary>
        /// Asynchronously maps search results to a paged collection of API content models,
        /// filtering by member access.
        /// </summary>
        /// <param name="searchResults">Examine search results containing content IDs</param>
        /// <param name="skip">Number of items skipped for pagination</param>
        /// <param name="take">Number of items per page</param>
        /// <param name="memberAccessService">Service to filter by member access</param>
        /// <returns>Paged view model with accessible API content items</returns>
        Task<PagedViewModel<ApiContent>> MapToApiContentAsync(
            ISearchResults searchResults,
            int skip,
            int take,
            IContentApiMemberAccessService memberAccessService);

        /// <summary>
        /// Extracts content IDs from search results.
        /// </summary>
        /// <param name="searchResults">Examine search results</param>
        /// <returns>Collection of content GUIDs</returns>
        IEnumerable<Guid> ExtractContentIds(ISearchResults searchResults);
    }
}
