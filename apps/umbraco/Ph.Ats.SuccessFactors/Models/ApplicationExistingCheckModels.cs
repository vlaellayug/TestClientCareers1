using System.Text.Json.Serialization;

namespace Ph.Ats.SuccessFactors.Models
{
    /// <summary>
    /// Minimal JobApplication row used to determine whether a candidate has already applied for a requisition.
    /// </summary>
    public sealed class ExistingJobApplicationMatch
    {
        [JsonPropertyName("applicationId")]
        public required string ApplicationId { get; set; }

        [JsonPropertyName("candidateId")]
        public required string CandidateId { get; set; }

        [JsonPropertyName("jobReqId")]
        public required string JobReqId { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("appStatusSetItemId")]
        public string? AppStatusSetItemId { get; set; }
    }

    /// <summary>
    /// Rich result returned when checking whether a candidate has already applied for a job.
    /// </summary>
    public sealed class ExistingApplicationCheckResult
    {
        public bool HasApplied { get; set; }

        public string? ApplicationId { get; set; }

        public string? CandidateId { get; set; }

        public string? JobReqId { get; set; }

        public string? Status { get; set; }

        public string? AppStatusSetItemId { get; set; }
    }
}
