using System.Text.Json.Serialization;
using Ph.Ats.WorkdayDirect.Converters;

namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Represents the data structure for a candidate's application, including personal details, attachments, screening questionnaires, and GDPR consent.
    /// This is what comes from the application form when a candidate applies for a job.
    /// </summary>
    public sealed class CandidateApplicationData
    {
        [JsonPropertyName("candidate")]
        public required CandidateDetails Candidate { get; set; }

        [JsonPropertyName("attachments")]
        public List<CandidateAttachment> Attachments { get; set; } = [];

        [JsonPropertyName("screening_questionnaires")]
        public List<CandidateQuestionnaire>? ScreeningQuestionnaires { get; set; }

        [JsonPropertyName("gdpr_consent")]
        public required CandidateGdprConsent GdprConsent { get; set; }

        /// <summary>
        /// The job reference ID for the job the candidate is applying for.
        /// </summary>
        [JsonPropertyName("job_id")]
        public required string JobId { get; set; }

        [JsonPropertyName("recruiting_stage")]
        public string? RecruitingStage { get; set; }
    }

    public abstract class CandidateBase
    {
        /// <summary>
        /// If the candidate is already in Workday, this will be their Workday reference ID.
        /// </summary>
        [JsonPropertyName("candidateId")]
        public string? CandidateId { get; set; }

        [JsonPropertyName("first_name")]
        public required string FirstName { get; set; }

        [JsonPropertyName("last_name")]
        public required string LastName { get; set; }

        [JsonPropertyName("email_address")]
        public required string EmailAddress { get; set; }
    }

    public sealed class CandidateDetails : CandidateBase
    {
        /// <summary>
        /// The candidate's preferred first name, if supplied. Only sent to Workday when the
        /// <see cref="Config.WorkdayApply.CollectPreferredName"/> flag is enabled.
        /// </summary>
        [JsonPropertyName("preferred_first_name")]
        public string? PreferredFirstName { get; set; }

        /// <summary>
        /// The candidate's preferred last name, if supplied. Only sent to Workday when the
        /// <see cref="Config.WorkdayApply.CollectPreferredName"/> flag is enabled.
        /// </summary>
        [JsonPropertyName("preferred_last_name")]
        public string? PreferredLastName { get; set; }

        [JsonPropertyName("phone_number")]
        public string? PhoneNumber { get; set; }

        /// <summary>
        /// This is a workday WID reference
        /// </summary>
        [JsonPropertyName("phone_type")]
        public string? PhoneTypeReference { get; set; }

        /// <summary>
        /// This is a workday WID reference
        /// </summary>
        [JsonPropertyName("phone_code")]
        public string? PhoneCodeReference { get; set; }

        [JsonPropertyName("location")]
        public CandidateLocation? Location { get; set; }

        [JsonPropertyName("social_links")]
        public List<CandidateSocialLink> SocialLinks { get; set; } = [];

        [JsonPropertyName("work_experience")]
        public List<CandidateWorkExperience> WorkExperience { get; set; } = [];

        [JsonPropertyName("education_experience")]
        public List<CandidateEducationExperience> EducationExperience { get; set; } = [];

        [JsonPropertyName("language_skills")]
        public List<CandidateLanguageExperience> LanguageExperience { get; set; } = [];

        [JsonPropertyName("gender")]
        public string? GenderTypeReference { get; set; }

        [JsonPropertyName("veteran_status")]
        public string? VeteranStatusReference { get; set; }

        [JsonPropertyName("ethnicity")]
        public string? EthnicityReference { get; set; }

        // Not used but kept for consistency
        [JsonPropertyName("availability_date")]
        public string? AvailabilityDate { get; set; }

        [JsonPropertyName("skills")]
        public string[] Skills { get; set; } = [];

        [JsonPropertyName("applicant_source")]
        public string? ApplicantSource { get; set; }

        public override string ToString()
        {
            return $"{FirstName} {LastName} ({EmailAddress})";
        }
    }

    public sealed class CandidateEducationExperience
    {
        [JsonPropertyName("school_name")]
        public required string SchoolName { get; set; }

        [JsonPropertyName("degree")]
        public string? DegreeReference { get; set; }

        [JsonPropertyName("field_of_study")]
        public string? FieldOfStudyReference { get; set; }

        [JsonPropertyName("grade_average")]
        public string? GradeAverage { get; set; }

        public override string ToString()
        {
            return $"{SchoolName} ({DegreeReference})";
        }
    }

    public sealed class CandidateGdprConsent
    {
        [JsonPropertyName("given")]
        public bool? Given { get; set; }
    }

    public sealed class CandidateLocation
    {
        /// <summary>
        /// The candidate's street address (Address Line 1). Only collected and sent to Workday when the
        /// <see cref="Config.WorkdayApply.CollectStreetAddress"/> flag is enabled.
        /// </summary>
        [JsonPropertyName("address_line_1")]
        public string? AddressLine1 { get; set; }

        [JsonPropertyName("city")]
        public string? City { get; set; }

        [JsonPropertyName("country")]
        public string? CountryCode { get; set; }

        [JsonPropertyName("post_code")]
        public string? PostCode { get; set; }

        [JsonPropertyName("region_code")]
        public string? RegionCode { get; set; }

        public override string ToString()
        {
            return $"{City}, {CountryCode}, {RegionCode}, {PostCode}";
        }
    }

    public sealed class CandidateQuestionnaire
    {
        [JsonPropertyName("questionnaire_id")]
        public required string QuestionnaireId { get; set; }

        [JsonPropertyName("answers")]
        public List<QuestionAnswer> Answers { get; set; } = [];

        public override string ToString()
        {
            return $"{QuestionnaireId}: {Answers.Count} answers";
        }
    }

    public sealed class QuestionAnswer
    {
        [JsonPropertyName("question_id")]
        public required string QuestionId { get; set; }

        [JsonPropertyName("type")]
        public required string Type { get; set; }

        [JsonPropertyName("order")]
        public required string Order { get; set; }

        [JsonConverter(typeof(SingleOrArrayConverter<string>))]
        [JsonPropertyName("answer")]
        public List<string> Answers { get; set; } = [];

        public override string ToString()
        {
            return $"{QuestionId}: ({Type}) [{Order}]";
        }
    }

    public sealed class CandidateSocialLink
    {
        [JsonPropertyName("url")]
        public required string Url { get; set; }

        public override string ToString()
        {
            return Url;
        }
    }

    public sealed class CandidateAttachment
    {
        [JsonPropertyName("name")]
        public required string FileName { get; set; }

        [JsonPropertyName("data")]
        public required string FileContent { get; set; }

        [JsonPropertyName("type")]
        public required string FileType { get; set; }

        [JsonPropertyName("content_type")]
        public string? ContentType { get; set; }

        public override string ToString()
        {
            return $"{FileName} ({FileType})";
        }
    }

    public sealed class CandidateWorkExperience
    {
        [JsonPropertyName("job_title")]
        public required string JobTitle { get; set; }

        [JsonPropertyName("company")]
        public required string Company { get; set; }

        [JsonPropertyName("location")]
        public string? Location { get; set; }

        [JsonPropertyName("current")]
        public bool CurrentlyWorkHere { get; set; }

        [JsonPropertyName("from")]
        public string? FromDate { get; set; }

        [JsonPropertyName("to")]
        public string? ToDate { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        public override string ToString()
        {
            return $"{JobTitle} at {Company} ({Location})";
        }
    }

    public sealed class CandidateLanguageExperience
    {
        /// <summary>
        /// This is a WID reference to the language.
        /// </summary>
        [JsonPropertyName("spoken")]
        public required string LanguageSpoken { get; set; }

        [JsonPropertyName("fluent")]
        public bool Fluent { get; set; }

        /// <summary>
        /// This is a WID/reference id for the Language Ability Type (for example Speak, Read, Write).
        /// </summary>
        /// <remarks>
        /// Collected on the generic application form only when <c>WorkdayApply.CollectLanguageAbility</c> is enabled.
        /// The lookup offered to candidates must be restricted to the tenant's enabled Language Ability Types via
        /// <c>WorkdayLookupFilters</c> (AllowedIds), otherwise Workday rejects the whole Put_Candidate request.
        /// When empty, the filtered default ability type is sent instead.
        /// </remarks>
        [JsonPropertyName("ability")]
        public string LanguageAbility { get; set; } = string.Empty;

        /// <summary>
        /// This is a WID/reference id for the Language Proficiency level (for example Beginner, Intermediate, Advanced).
        /// </summary>
        /// <remarks>
        /// Collected on the generic application form only when <c>WorkdayApply.CollectLanguageAbility</c> is enabled.
        /// The lookup offered to candidates must be restricted to the tenant's enabled Language Proficiency Levels via
        /// <c>WorkdayLookupFilters</c> (AllowedIds): the global Language_Proficiency_ID list includes values outside the
        /// tenant's configured levels, which Workday rejects. Optional — omitted from Put_Candidate when empty.
        /// </remarks>
        [JsonPropertyName("proficiency")]
        public string LanguageProficiency { get; set; } = string.Empty;

        public override string ToString()
        {
            return $"{LanguageSpoken} [{Fluent}]";
        }
    }
}
