using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Request model for batch job retrieval endpoint
    /// </summary>
    public class JobBatchRequest
    {
        /// <summary>
        /// Array of job IDs to retrieve (max: 50)
        /// </summary>
        [Required]
        [MaxLength(50, ErrorMessage = "Maximum of 50 job IDs allowed per request")]
        [MinLength(1, ErrorMessage = "At least 1 job ID is required")]
        [JsonPropertyName("jobIds")]
        public List<string> JobIds { get; set; } = [];
    }
}
