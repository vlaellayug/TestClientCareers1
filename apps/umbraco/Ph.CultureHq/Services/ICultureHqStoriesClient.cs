namespace Ph.CultureHq.Services
{
    /// <summary>
    /// Server-side client for the CultureHQ Trusted Partner Approved Stories API.
    /// </summary>
    public interface ICultureHqStoriesClient
    {
        /// <summary>
        /// Fetches a page of APPROVED / PUBLISHED stories for the configured organisation.
        /// </summary>
        /// <param name="query">Optional natural-language search query. When empty, the latest approved stories are returned.</param>
        /// <param name="limit">Requested page size; clamped to 1–50 (defaults to 20 when out of range).</param>
        /// <param name="cursor">Optional cursor from a previous response's <c>nextCursor</c>.</param>
        /// <param name="cancellationToken">A cancellation token.</param>
        /// <returns>A typed result with the mapped stories and pagination, or a failure outcome.</returns>
        Task<CultureHqStoriesResult> GetApprovedStoriesAsync(
            string? query,
            int limit,
            string? cursor,
            CancellationToken cancellationToken = default);
    }
}
