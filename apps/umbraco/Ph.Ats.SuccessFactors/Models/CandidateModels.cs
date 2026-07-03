using System.Text.Json;
using System.Text.Json.Serialization;
using Ph.Ats.SuccessFactors.Parsers;

namespace Ph.Ats.SuccessFactors.Models
{
    /// <summary>
    /// Represents the OData fields to select when querying candidates
    /// </summary>
    internal static class CandidateSelect
    {
        public const string Basic = "candidateId,firstName,lastName,primaryEmail,contactEmail,cellPhone,country,creationDateTime";
        public const string BasicWithAddress = Basic + ",city,zip";
    }

    /// <summary>
    /// Core candidate fields shared by multiple models
    /// </summary>
    public abstract class CandidateCore
    {
        [JsonPropertyName("salutation")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SapRef? Salutation { get; set; } // this is for setting only, not returned in responses

        [JsonPropertyName("firstName")]
        public required string FirstName { get; set; }

        [JsonPropertyName("lastName")]
        public required string LastName { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("cellPhone")]
        public string? CellPhone { get; set; }

        [JsonPropertyName("contactEmail")]
        public required string ContactEmail { get; set; }
    }

    /// <summary>
    /// Profile data shared between candidates and job applicants
    /// </summary>
    public abstract class PersonProfileOData : CandidateCore
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("address")]
        public string? Address { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("city")]
        public string? City { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("zip")]
        public string? Zip { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("state")]
        public SapNav? State { get; set; }
    }

    /// <summary>
    /// Profile data sent when creating a candidate.
    /// </summary>
    public abstract class CandidateProfileOData : PersonProfileOData
    {
        [JsonPropertyName("education")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SapListWrapper<SapEducation>? Education { get; set; }

        [JsonPropertyName("outsideWorkExperience")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SapListWrapper<SapWork>? WorkExperience { get; set; }

        [JsonPropertyName("resume")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SapAttachment? Resume { get; set; }

        /// <summary>
        /// Tenant-configured extra OData properties merged at the entity root by the application mapper.
        /// </summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? Extensions { get; set; }
    }

    /// <summary>
    /// Profile data sent when creating a job application.
    /// </summary>
    public abstract class JobApplicationProfileOData : CandidateProfileOData
    {
        [JsonPropertyName("coverLetter")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SapAttachment? CoverLetter { get; set; }
    }

    /// <summary>
    /// Represents basic candidate information
    /// </summary>
    public class CandidateBasic : CandidateCore
    {
        /// <summary>
        /// Unique candidate ID
        /// </summary>
        [JsonPropertyName("candidateId")]
        public required string CandidateId { get; set; }

        [JsonPropertyName("primaryEmail")]
        public string? PrimaryEmail { get; set; }

        [JsonPropertyName("country")]
        public required string Country { get; set; }

        [JsonPropertyName("creationDateTime")]
        [JsonConverter(typeof(SapODataDateConverter))]
        public DateTime CreationDateTime { get; set; }

        public override string ToString()
        {
            return $"{FirstName} {LastName} ({CandidateId})";
        }
    }

    /// <summary>
    /// Represents basic candidate information including some address fields
    /// </summary>
    public class CandidateWithAddress : CandidateBasic
    {
        [JsonPropertyName("city")]
        public string? City { get; set; }

        [JsonPropertyName("zip")]
        public string? Zip { get; set; }
    }

    /// <summary>
    /// Candidate model used to create a new candidate
    /// </summary>
    public sealed class CandidateCreate : CandidateProfileOData
    {
        /// <summary>
        /// Primary email is required when creating a candidate, which is usually mapped from contact email.
        /// </summary>
        [JsonPropertyName("primaryEmail")]
        public required string PrimaryEmail { get; set; }

        /// <summary>
        /// This is either the 2/3-letter country code or the full country name.
        /// </summary>
        [JsonPropertyName("country")]
        public required string Country { get; set; }

        /// <summary>
        /// Optional tags to add to the candidate profile
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("tags")]
        public Tag[]? Tags { get; set; }

        /// <summary>
        /// This should always be set to "true" when creating a candidate via API.
        /// </summary>
        [JsonPropertyName("agreeToPrivacyStatement")]
        public string? AgreeToPrivacyStatement { get; set; } = "true";

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("patnerSource")]
        public string? PartnerSource { get; set; }

        public override string ToString()
        {
            return $"{ContactEmail} - {FirstName} {LastName}";
        }
    }

    /// <summary>
    /// Minimal candidate fields returned after create/update.
    /// Extra fields from SF are ignored.
    /// </summary>
    public sealed class CandidateCreateResult : CandidateCore
    {
        [JsonPropertyName("candidateId")]
        public required string CandidateId { get; set; }

        [JsonPropertyName("country")]
        public required string Country { get; set; }
    }

    /// <summary>
    /// Education (shared by candidate and job appplication)
    /// </summary>
    /// <remarks>
    /// In many tenants major and degree don't seem to be present
    /// </remarks>
    public sealed class SapEducation
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("school")]
        public string? School { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("degree")]
        public string? Degree { get; set; } // this may need to be a SapRef or Nav depending on setup

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("major")]
        public string? Major { get; set; }

        [JsonPropertyName("startDate")]
        [JsonConverter(typeof(SapODataNullableDateConverter))]
        public DateTime? StartDate { get; set; }

        [JsonPropertyName("endDate")]
        [JsonConverter(typeof(SapODataNullableDateConverter))]
        public DateTime? EndDate { get; set; }

        public override string ToString()
        {
            return $"{School} ({StartDate:MM-yyyy} - {EndDate:MM-yyyy})";
        }
    }

    /// <summary>
    /// Work experience / employment history (shared by candidate and job application)
    /// </summary>
    public sealed class SapWork
    {
        [JsonPropertyName("employer")]
        public string? Employer { get; set; }

        [JsonPropertyName("startTitle")]
        public string? StartTitle { get; set; }

        [JsonPropertyName("startDate")]
        [JsonConverter(typeof(SapODataNullableDateConverter))]
        public DateTime? StartDate { get; set; }

        [JsonPropertyName("endDate")]
        [JsonConverter(typeof(SapODataNullableDateConverter))]
        public DateTime? EndDate { get; set; }

        public override string ToString()
        {
            return $"{StartTitle} at {Employer} ({StartDate:MM-yyyy} - {EndDate:MM-yyyy})";
        }
    }

    /// <summary>
    /// Used for finding candidates by various criteria
    /// </summary>
    /// <param name="Email">The candidate email (required)</param>
    /// <param name="CandidateId">The candidate ID</param>
    /// <param name="FirstName">First Name</param>
    /// <param name="LastName">Last Name</param>
    /// <param name="Zip">Post code</param>
    /// <param name="CellPhone">Cell Phone</param>
    public sealed record CandidateFindRequest(
        string Email,
        string? CandidateId = null,
        string? FirstName = null,
        string? LastName = null,
        string? Zip = null,
        string? CellPhone = null
    );
}
