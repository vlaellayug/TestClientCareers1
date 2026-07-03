namespace Ph.JobsBoard.Facets
{
    /// <summary>
    /// Service for retrieving job filter facets from Search
    /// </summary>
    public interface IJobFacetService
    {
        /// <summary>
        /// Gets faceted filter values with counts from Search
        /// </summary>
        /// <param name="filter">Optional OData filter to apply before faceting (for refined facets based on search criteria)</param>
        /// <param name="culture">Culture for filtering results</param>
        /// <param name="useCache">Whether to use cached results (default: true)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Faceted filter values with counts</returns>
        Task<JobSearchFacets> GetJobFacetsAsync(string? filter = null, string? culture = null, bool useCache = true, CancellationToken cancellationToken = default);
    }
}
