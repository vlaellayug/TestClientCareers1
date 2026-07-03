using System.Text.Json.Serialization;

namespace Ph.Ats.SuccessFactors.Models
{
    // --- Main JobApplication Payload ---

    /// <summary>
    /// Main job application creation model.
    /// </summary>
    public class JobApplicationCreate : JobApplicationProfileOData
    {
        /// <summary>
        /// The ID of the job being applied to
        /// </summary>
        [JsonPropertyName("jobReqId")]
        public required string JobReqId { get; set; }

        /// <summary>
        /// The ID of the candidate applying for the job
        /// </summary>
        [JsonPropertyName("candidateId")]
        public required string CandidateId { get; set; }

        /// <summary>
        /// The 2 letter ISO country code for the application eg. "US" or "GB"
        /// </summary>
        [JsonPropertyName("countryCode")]
        public required string CountryCode { get; set; }

        // --- Scalars ---

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("gender")]
        public string? Gender { get; set; } // this seems to be free text, rather than a SapRef

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("formerEmployee")]
        public bool? FormerEmployee { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("source")]
        public string? Source { get; set; }

        // --- Picklists (Using SapRef) ---

        [JsonPropertyName("ethnicity")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SapNav? Ethnicity { get; set; }

        [JsonPropertyName("veteranStatus")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SapNav? VeteranStatus { get; set; }

        [JsonPropertyName("disabilityStatus")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SapNav? DisabilityStatus { get; set; }

        [JsonPropertyName("candidateSource")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SapRef? CandidateSource { get; set; }

        // --- Collections ---

        [JsonPropertyName("jobApplicationQuestionResponse")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SapQuestionResponse>? Questions { get; set; }

        // --- Conviction Fields ---

        [JsonPropertyName("conviction_response")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SapRef? ConvictionResponse { get; set; }

        [JsonPropertyName("conviction_details")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ConvictionDetails { get; set; }
    }

    // --- Sub-Entities ---

    /// <summary>
    /// Screening question answer model.
    /// </summary>
    public class SapQuestionResponse
    {
        [JsonPropertyName("order")]
        public required string Order { get; set; }

        [JsonPropertyName("answer")]
        public required string Answer { get; set; }

        public override string ToString() => $"({Order}) {Answer}";
    }

    /// <summary>
    /// SAP attachment model for resumes and other files.
    /// </summary>
    public class SapAttachment
    {
        [JsonPropertyName("__metadata")]
        public Meta Metadata { get; } = new() { Type = "SFOData.Attachment" };

        [JsonPropertyName("module")]
        public string Module { get; set; } = "RECRUITING";

        [JsonPropertyName("moduleCategory")]
        public string ModuleCategory { get; set; } = "RESUME";

        [JsonPropertyName("ownerIdType")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? OwnerIdType { get; set; }

        [JsonPropertyName("viewable")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? Viewable { get; set; }

        [JsonPropertyName("fileName")]
        public required string FileName { get; set; }

        [JsonPropertyName("fileContent")]
        public required string FileContent { get; set; } // Base64

        public class Meta
        {
            [JsonPropertyName("type")] public string Type { get; set; } = "";
        }
    }

    /// <summary>
    /// Gets the result of a successful job application creation.
    /// </summary>
    public sealed class ApplicationCreateResult : CandidateCore
    {
        [JsonPropertyName("candidateId")]
        public required string CandidateId { get; set; }

        [JsonPropertyName("jobReqId")]
        public required string JobReqId { get; set; }

        [JsonPropertyName("applicationId")]
        public required string ApplicationId { get; set; }

        [JsonPropertyName("countryCode")]
        public required string CountryCode { get; set; }
    }
}
