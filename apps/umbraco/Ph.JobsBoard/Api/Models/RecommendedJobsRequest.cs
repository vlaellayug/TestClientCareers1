using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Request model for personalized job recommendations endpoint
    /// </summary>
    public class RecommendedJobsRequest
    {
        /// <summary>
        /// Array of viewed jobs with their view counts
        /// </summary>
        [Required]
        [JsonPropertyName("viewedJobs")]
        public List<ViewedJob> ViewedJobs { get; set; } = [];

        /// <summary>
        /// Maximum number of recommended jobs to return (default: 10, max: 20)
        /// </summary>
        [Range(1, 20)]
        [JsonPropertyName("maxJobs")]
        public int MaxJobs { get; set; } = 10;
    }

    /// <summary>
    /// Represents a single viewed job with its view count
    /// </summary>
    public class ViewedJob
    {
        /// <summary>
        /// The job ID
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        [JsonPropertyName("jobId")]
        public string JobId { get; set; } = string.Empty;

        /// <summary>
        /// Number of times this job has been viewed (minimum: 1)
        /// </summary>
        [Range(1, int.MaxValue)]
        [JsonPropertyName("viewCount")]
        public int ViewCount { get; set; } = 1;
    }
}
