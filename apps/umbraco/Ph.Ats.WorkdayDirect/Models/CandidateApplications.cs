using System.Text.Json.Serialization;

namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Represents the data structure for a candidate's applications, including personal details and the jobs they have applied to.
    /// </summary>
    public sealed class CandidateApplications
    {
        [JsonPropertyName("candidate")]
        public required CandidateDetails Candidate { get; set; }

        [JsonPropertyName("jobs")]
        public required List<JobAppliedTo> JobsAppliedTo { get; set; } = [];

        public override string ToString() => $"Candidate: {Candidate.FirstName} {Candidate.LastName}, Applications: {JobsAppliedTo.Count} job(s) applied to.";
    }

    /// <summary>
    /// Represents details of the job applied for by a candidate.
    /// </summary>
    public sealed class JobAppliedTo
    {
        [JsonPropertyName("applicationId")]
        public required string ApplicationId { get; set; }

        [JsonPropertyName("applicationRef")]
        public required string ApplicationRef { get; set; }

        [JsonPropertyName("jobReqId")]
        public required string JobRequisitionId { get; set; }

        [JsonPropertyName("jobReqRef")]
        public required string JobRequisitionRef { get; set; }

        [JsonPropertyName("appliedDate")]
        public DateTime? AppliedDate { get; set; }

        [JsonPropertyName("stageRef")]
        public required string StageRef { get; set; }

        [JsonPropertyName("stageName")]
        public required string StageName { get; set; }

        public override string ToString()
        {
            return $"Application ID: {ApplicationId}, Job Requisition ID: {JobRequisitionId}, Applied Date: {AppliedDate?.ToString("yyyy-MM-dd")}, Stage: {StageName}";
        }
    }
}
