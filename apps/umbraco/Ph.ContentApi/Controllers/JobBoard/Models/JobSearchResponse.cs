using Ph.JobsBoard.Api.Models;

namespace Ph.ContentApi.Controllers.JobBoard.Models
{
    /// <summary>
    /// Response model for job search endpoint
    /// </summary>
    public class JobSearchResponse
    {
        /// <summary>
        /// Total number of matching jobs
        /// </summary>
        public long TotalCount { get; set; }

        /// <summary>
        /// Current page number
        /// </summary>
        public int Page { get; set; }

        /// <summary>
        /// Number of results per page
        /// </summary>
        public int PageSize { get; set; }

        /// <summary>
        /// Total number of pages
        /// </summary>
        public int TotalPages { get; set; }

        /// <summary>
        /// List of job results for this page
        /// </summary>
        public List<JobResult> Jobs { get; set; } = [];

        /// <summary>
        /// Optional filter metadata with counts (included when IncludeFilters=true)
        /// </summary>
        public JobFiltersResponse? Filters { get; set; }

        /// <summary>
        /// Debug information (only populated when DebugMode=true)
        /// </summary>
        public object? DebugInfo { get; set; }
    }
}
