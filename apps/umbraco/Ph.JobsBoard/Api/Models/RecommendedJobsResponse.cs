namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Response model for recommended jobs endpoint
    /// </summary>
    public class RecommendedJobsResponse
    {
        /// <summary>
        /// Total number of recommended jobs returned
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// List of recommended job results
        /// </summary>
        public List<JobResult> Jobs { get; set;  } = [];
    }
}
