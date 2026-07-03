namespace Ph.JobsBoard.Facets
{
    /// <summary>
    /// Exposes facet metadata from job search responses that support faceting.
    /// </summary>
    public interface IJobSearchFacetsResponse
    {
        /// <summary>
        /// Gets the facets from the underlying job search provider, if requested.
        /// </summary>
        JobSearchFacets? Facets { get; }
    }
}
