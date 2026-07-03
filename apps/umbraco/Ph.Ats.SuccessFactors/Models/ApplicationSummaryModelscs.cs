using System.Text.Json.Serialization;
using Ph.Ats.SuccessFactors.Parsers;

namespace Ph.Ats.SuccessFactors.Models
{
    /* These summary DTOs are mainly used by the dashboard */

    public sealed class JobApplicationSummary
    {
        [JsonPropertyName("applicationId")]
        public required string ApplicationId { get; set; }

        [JsonPropertyName("lastModifiedDateTime")]
        [JsonConverter(typeof(SapODataDateConverter))]
        public DateTime LastModifiedDateTime { get; set; }

        [JsonPropertyName("candidate")]
        public JobApplicationCandidateSummary? Candidate { get; set; }

        [JsonPropertyName("jobRequisition")]
        public JobApplicationRequisitionSummary? JobRequisition { get; set; }
    }

    public sealed class JobApplicationCandidateSummary
    {
        [JsonPropertyName("candidateId")]
        public required string CandidateId { get; set; }

        [JsonPropertyName("firstName")]
        public required string FirstName { get; set; }

        [JsonPropertyName("lastName")]
        public required string LastName { get; set; }

        [JsonPropertyName("contactEmail")]
        public string? ContactEmail { get; set; }

        [JsonPropertyName("primaryEmail")]
        public string? PrimaryEmail { get; set; }
    }

    public sealed class JobApplicationRequisitionSummary
    {
        [JsonPropertyName("jobReqId")]
        public required string JobReqId { get; set; }

        // JSON: jobReqLocale: { results: [ { jobTitle: "Engineer I" } ] }
        [JsonPropertyName("jobReqLocale")]
        public SapListWrapper<JobRequisitionLocaleSummary>? JobReqLocale { get; set; }

        // Convenience (not serialized): pick the first locale title if present
        [JsonIgnore]
        public string? JobTitle => JobReqLocale?.Results?.FirstOrDefault()?.JobTitle;
    }

    public sealed class JobRequisitionLocaleSummary
    {
        [JsonPropertyName("jobTitle")]
        public string? JobTitle { get; set; }
    }
}
