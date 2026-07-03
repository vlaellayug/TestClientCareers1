using Ph.JobsBoard.Search;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Represents a job searching service
    /// </summary>
    public interface IJobSearchService<T> where T : class
    {
        /// <summary>
        /// Performs a search of the jobs asynchronously
        /// </summary>
        /// <param name="criteria">The search criteria parameters</param>
        /// <param name="culture">The optional culture</param>
        /// <param name="useCache">When true fetches the results from cache</param>
        /// <param name="disableSettingOfSession">For GTS search: Set to <c>true</c> to skip saving the request ID to the session. Useful when calling from background tasks where session is not available (e.g. job alerts).</param>
        /// <param name="includeFacets">When true includes faceted filter counts in the response (Azure Search only)</param>
        /// <returns>The search response</returns>
        Task<IJobSearchResponse<T>> SearchJobsAsync(JobSearchCriteria criteria, string? culture = null, bool useCache = false, bool disableSettingOfSession = false, bool includeFacets = false, CancellationToken cancellationToken = default);
    }
}