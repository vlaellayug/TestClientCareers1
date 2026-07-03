using System.Text.Json.Serialization;

namespace Ph.Ats.SuccessFactors.Models
{
    /// <summary>
    /// Matches the front-end job application submission model.
    /// </summary>
    /// <remarks>
    /// This is simpler than the JSON structure sent to SF, as some fields are flattened here for easier mapping.
    /// This later gets mapped to <see cref="JobApplicationCreate"/> using the <see cref="Services.ApplicationMapper"/> for sending to SuccessFactors.
    /// </remarks>
    public class JobApplicationRequest
    {
        public string? CandidateId { get; set; } // optional, for updates

        public required string JobReqId { get; set; } // job ID
        public required string CountryCode { get; set; } // 2-letter country code
        public string? Salutation { get; set; }
        public required string FirstName { get; set; }
        public required string LastName { get; set; }

        // This accepts the "contactEmail" from FE
        public required string ContactEmail { get; set; }
        public string? CellPhone { get; set; }

        public string? Address { get; set; }
        public string? City { get; set; }
        public string? Zip { get; set; }
        public string? State { get; set; } // "20551" string from FE

        public string? Gender { get; set; }
        public bool? FormerEmployee { get; set; }

        // Picklists as strings (FE sends "19117", not object)
        public string? Ethnicity { get; set; }
        public string? VeteranStatus { get; set; }
        public string? DisabilityStatus { get; set; }
        public string? CandidateSource { get; set; }

        // Conviction Fields
        public string? ConvictionResponse { get; set; }
        public string? ConvictionDetails { get; set; } // string not ID

        // Raw Lists from FE
        public List<FeQuestion>? JobApplicationQuestionResponse { get; set; }
        public List<FeEducation>? Education { get; set; }
        public List<FeWork>? WorkExperience { get; set; }

        // Resume Fields (Flat)
        [JsonPropertyName("resume_content")]
        public string? ResumeContent { get; set; }

        [JsonPropertyName("resume_content_filename")]
        public string? ResumeFileName { get; set; }

        [JsonPropertyName("resume_content_mimetype")]
        public string? ResumeMimeType { get; set; }

        // Cover Letter Fields (Flat)
        [JsonPropertyName("cover_letter_content")]
        public string? CoverLetterContent { get; set; }

        [JsonPropertyName("cover_letter_content_filename")]
        public string? CoverLetterFileName { get; set; }

        [JsonPropertyName("cover_letter_content_mimetype")]
        public string? CoverLetterMimeType { get; set; }

        /// <summary>
        /// Tenant-configured extra values to merge into the candidate OData payload.
        /// Keyed by SAP property name; defaults empty so existing callers are unaffected.
        /// </summary>
        [JsonIgnore]
        public Dictionary<string, ExtraFieldValue> CandidateExtraFields { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Tenant-configured extra values to merge into the job-application OData payload.
        /// </summary>
        [JsonIgnore]
        public Dictionary<string, ExtraFieldValue> JobApplicationExtraFields { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// A single tenant-configured value awaiting merge into the SAP OData payload.
    /// </summary>
    public sealed class ExtraFieldValue
    {
        public required string SapField { get; set; }

        /// <summary>
        /// Wrap mode echoed from <c>SuccessFactorsExtraFieldDefinition.Wrap</c>.
        /// </summary>
        public required string Wrap { get; set; }

        public string? NavEntityName { get; set; }

        /// <summary>
        /// Submitted value (string-form, coerced by the merge helper according to <see cref="Wrap"/>).
        /// </summary>
        public string? RawValue { get; set; }
    }

    public class FeQuestion
    {
        public string? Order { get; set; }
        public string? Answer { get; set; }

        public override string ToString() => $"({Order}) {Answer}";
    }

    public class FeEducation
    {
        [JsonPropertyName("school_name")]
        public string? SchoolName { get; set; }

        [JsonPropertyName("degree")]
        public string? Degree { get; set; }

        [JsonPropertyName("major")]
        public string? Major { get; set; }

        [JsonPropertyName("from")]
        public DateTime? From { get; set; } // System.Text.Json handles ISO string auto-magic

        [JsonPropertyName("to")]
        public DateTime? To { get; set; }

        public override string ToString() => $"{SchoolName} ({From} - {To})";
    }

    public class FeWork
    {
        [JsonPropertyName("company")]
        public string? Company { get; set; }

        [JsonPropertyName("job_title")]
        public string? JobTitle { get; set; }

        [JsonPropertyName("from")]
        public DateTime? From { get; set; }

        [JsonPropertyName("to")]
        public DateTime? To { get; set; }

        [JsonPropertyName("current")]
        public bool Current { get; set; }

        public override string ToString() => $"{JobTitle} at {Company} ({From} - {To})";
    }
}
