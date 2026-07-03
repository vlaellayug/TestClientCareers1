using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Ph.BasePackage.Configuration;

namespace Ph.EasyApply.Abstractions.Models
{
    /// <summary>
    /// Represents a generic CV parsing request.
    /// </summary>
    public sealed class ApplicationCvParseRequest
    {
        /// <summary>
        /// Gets or sets the source file stream to parse.
        /// </summary>
        public required Stream FileStream { get; init; }

        /// <summary>
        /// Gets or sets the uploaded file name.
        /// </summary>
        public required string FileName { get; init; }

        /// <summary>
        /// Gets or sets the content type when available.
        /// </summary>
        public string? ContentType { get; init; }

        /// <summary>
        /// Gets or sets the optional language code (e.g. "en", "fr") that can guide parsing behaviour.
        /// </summary>
        public string? LanguageCode { get; init; }

        /// <summary>
        /// Gets or sets an optional provider hint that can guide parsing behaviour.
        /// </summary>
        public ApplicationFormProvider? Provider { get; init; }
    }

    public abstract class BaseApplicationCvParseRequest
    {
        /// <summary>
        /// Gets or sets the base64 encoded file contents.
        /// </summary>
        [Required]
        [JsonPropertyName("base64")]
        public required string Base64 { get; init; }

        /// <summary>
        /// Gets or sets the uploaded file name.
        /// </summary>
        [Required]
        [JsonPropertyName("fileName")]
        public required string FileName { get; init; }

        /// <summary>
        /// Gets or sets the content type when available.
        /// </summary>
        [JsonPropertyName("contentType")]
        public string? ContentType { get; init; }

        /// <summary>
        /// Gets or sets the optional language code (e.g. "en", "fr") that can guide parsing behaviour.
        /// </summary>
        [JsonPropertyName("languageCode")]
        public string? LanguageCode { get; init; }
    }

    /// <summary>
    /// Represents a CV parsing request where the file contents are provided as a base64 string, intended for API requests.
    /// </summary>
    public sealed class ApplicationCvParseBase64ApiRequest : BaseApplicationCvParseRequest
    {
        /// <summary>
        /// Gets or sets an optional provider hint that can guide parsing behaviour.
        /// </summary>
        [JsonPropertyName("provider")]
        public string? Provider { get; init; }
    }

    /// <summary>
    /// Represents a generic base64 CV parsing request.
    /// </summary>
    public sealed class ApplicationCvParseBase64Request : BaseApplicationCvParseRequest
    {
        /// <summary>
        /// Gets or sets an optional provider hint that can guide parsing behaviour.
        /// </summary>
        [JsonConverter(typeof(JsonStringEnumConverter))]
        [JsonPropertyName("provider")]
        public ApplicationFormProvider? Provider { get; init; }
    }

    /// <summary>
    /// Represents the result of a CV parsing operation before it is wrapped for HTTP.
    /// </summary>
    public sealed class ApplicationCvParseResult
    {
        /// <summary>
        /// Gets or sets the parsed candidate data.
        /// </summary>
        public required ParsedCandidateDto Data { get; init; }

        /// <summary>
        /// Gets or sets any warnings raised during parsing.
        /// </summary>
        public IReadOnlyList<string> Warnings { get; init; } = [];

        /// <summary>
        /// The optional provider that was used for parsing.
        /// </summary>
        public ApplicationFormProvider? Provider { get; init; }
    }

    /// <summary>
    /// Represents the HTTP response payload returned when a CV is parsed.
    /// </summary>
    public sealed class ApplicationCvParseResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; init; }

        [JsonPropertyName("data")]
        public ParsedCandidateDto? Data { get; init; }

        [JsonPropertyName("message")]
        public string? Message { get; init; }

        [JsonPropertyName("warnings")]
        public IReadOnlyList<string> Warnings { get; init; } = [];

        [JsonPropertyName("provider")]
        public string? Provider { get; init; }
    }

    /// <summary>
    /// Represents normalized candidate data extracted from a CV.
    /// Field names are aligned with the generated application form field IDs so the frontend can map directly.
    /// </summary>
    public class ParsedCandidateDto
    {
        [JsonPropertyName("candidateId")]
        public string? CandidateId { get; set; }

        [JsonPropertyName("firstName")]
        public string? FirstName { get; set; }

        [JsonPropertyName("lastName")]
        public string? LastName { get; set; }

        [JsonPropertyName("company")]
        public string? Company { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("emailAddress")]
        public string? EmailAddress { get; set; }

        [JsonPropertyName("phoneNumber")]
        public string? PhoneNumber { get; set; }

        [JsonPropertyName("phoneType")]
        public string? PhoneType { get; set; }

        [JsonPropertyName("phoneCode")]
        public string? PhoneCode { get; set; }

        [JsonPropertyName("gender")]
        public string? Gender { get; set; }

        [JsonPropertyName("availabilityDate")]
        public string? AvailabilityDate { get; set; }

        [JsonPropertyName("summary")]
        public string? Summary { get; set; }

        [JsonPropertyName("socialLinks")]
        public List<ParsedCandidateSocialLinkDto>? SocialLinks { get; set; } = [];

        [JsonPropertyName("location")]
        public ParsedCandidateLocationDto Location { get; set; } = new();

        [JsonPropertyName("workExperience")]
        public List<ParsedCandidateWorkExperienceDto>? WorkExperience { get; set; } = [];

        [JsonPropertyName("educationExperience")]
        public List<ParsedCandidateEducationExperienceDto>? EducationExperience { get; set; } = [];

        [JsonPropertyName("languageSkills")]
        public List<ParsedCandidateLanguageSkillDto>? LanguageSkills { get; set; } = [];

        [JsonPropertyName("skills")]
        public string[] Skills { get; set; } = [];

        /// <summary>
        /// Gets whether the parsed candidate has a usable email address.
        /// </summary>
        public bool HasEmailAddress() => !string.IsNullOrWhiteSpace(EmailAddress) && EmailAddress.Contains('@');
    }

    /// <summary>
    /// Represents normalized parsed candidate location data.
    /// </summary>
    public sealed class ParsedCandidateLocationDto
    {
        [JsonPropertyName("city")]
        public string? City { get; set; }

        [JsonPropertyName("country")]
        public string? Country { get; set; }

        [JsonPropertyName("postCode")]
        public string? PostCode { get; set; }

        [JsonPropertyName("region")]
        public string? Region { get; set; }

        [JsonPropertyName("address")]
        public string? Address { get; set; }
    }

    /// <summary>
    /// Represents a parsed social link.
    /// </summary>
    public sealed class ParsedCandidateSocialLinkDto
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }

    /// <summary>
    /// Represents parsed education experience. Field names mirror the form's education section.
    /// </summary>
    public sealed class ParsedCandidateEducationExperienceDto
    {
        [JsonPropertyName("school")]
        public string? School { get; set; }

        [JsonPropertyName("degree")]
        public string? Degree { get; set; }

        [JsonPropertyName("fieldOfStudy")]
        public string? FieldOfStudy { get; set; }

        [JsonPropertyName("gradeAverage")]
        public string? GradeAverage { get; set; }

        [JsonPropertyName("startDate")]
        public string? StartDate { get; set; }

        [JsonPropertyName("endDate")]
        public string? EndDate { get; set; }
    }

    /// <summary>
    /// Represents parsed language skills.
    /// </summary>
    public sealed class ParsedCandidateLanguageSkillDto
    {
        [JsonPropertyName("language")]
        public string? Language { get; set; }

        [JsonPropertyName("fluent")]
        public bool? Fluent { get; set; }

        [JsonPropertyName("proficiency")]
        public string? Proficiency { get; set; }
    }

    /// <summary>
    /// Represents parsed work experience. Field names mirror the form's workExperience section.
    /// </summary>
    public sealed class ParsedCandidateWorkExperienceDto
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("company")]
        public string? Company { get; set; }

        [JsonPropertyName("location")]
        public string? Location { get; set; }

        [JsonPropertyName("current")]
        public bool? Current { get; set; }

        [JsonPropertyName("startDate")]
        public string? StartDate { get; set; }

        [JsonPropertyName("endDate")]
        public string? EndDate { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}
