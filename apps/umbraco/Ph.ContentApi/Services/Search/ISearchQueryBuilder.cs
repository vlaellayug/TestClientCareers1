using Examine;
using Examine.Search;

namespace Ph.ContentApi.Services.Search
{
    /// <summary>
    /// Service for building Examine search queries with filtering and sorting capabilities.
    /// </summary>
    public interface ISearchQueryBuilder
    {
        /// <summary>
        /// Builds an Examine query with the specified filters and sorts.
        /// </summary>
        /// <param name="filters">Collection of field-value filter pairs</param>
        /// <param name="sorts">Collection of field-direction sort pairs</param>
        /// <param name="culture">Culture context for the search</param>
        /// <param name="skip">Number of items to skip for pagination</param>
        /// <param name="take">Number of items to return</param>
        /// <returns>Search results containing matching content IDs</returns>
        ISearchResults ExecuteQuery(
            (string type, string value)? fetch,
            IEnumerable<(string field, string value)> filters,
            IEnumerable<(string field, bool ascending)> sorts,
            string? culture,
            int skip,
            int take);
    }
}