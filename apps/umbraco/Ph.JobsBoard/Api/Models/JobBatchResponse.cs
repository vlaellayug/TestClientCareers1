namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Response model for batch job retrieval endpoint
    /// </summary>
    public class JobBatchResponse
    {
        /// <summary>
        /// Total number of jobs returned
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// List of job summaries
        /// </summary>
        public List<JobResult> Jobs { get; set; } = [];
    }
}
