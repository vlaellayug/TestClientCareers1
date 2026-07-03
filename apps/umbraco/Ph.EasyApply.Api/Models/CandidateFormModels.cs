using System.Text.Json.Serialization;

namespace Ph.EasyApply.Api.Models
{
    /// <summary>
    /// Represents candidate data used by the CRM integration.
    /// </summary>
    public sealed class CandidateModel
    {
        [JsonPropertyName("first_name")]
        public string? FirstName { get; set; }

        [JsonPropertyName("last_name")]
        public string? LastName { get; set; }

        [JsonPropertyName("company")]
        public string? Company { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("email_address")]
        public string? EmailAddress { get; set; }

        public bool HasEmailAddress() => !string.IsNullOrWhiteSpace(EmailAddress) && EmailAddress.Contains('@');

        [JsonPropertyName("phone_number")]
        public string? PhoneNumber { get; set; }

        [JsonPropertyName("gender")]
        public string? Gender { get; set; }

        [JsonPropertyName("availability_date")]
        public string? AvailabilityDate { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");

        [JsonPropertyName("social_links")]
        public List<SocialLink>? SocialLinks { get; set; }

        [JsonPropertyName("location")]
        public CandidateLocation Location { get; set; } = new CandidateLocation();

        [JsonPropertyName("work_experience")]
        public List<WorkExperience>? WorkExperience { get; set; } = [];

        [JsonPropertyName("education_experience")]
        public List<EducationExperience>? EducationExperience { get; set; } = [];

        [JsonPropertyName("language_skills")]
        public List<LanguageSkill>? LanguageSkills { get; set; } = [];

        [JsonPropertyName("skills")]
        public string[] Skills { get; set; } = [];

        public override string ToString() => $"Name: {FirstName} {LastName} Email: {EmailAddress}, Phone: {PhoneNumber}";
    }

    /// <summary>
    /// Represents a candidate location used by the CRM integration.
    /// </summary>
    public sealed class CandidateLocation
    {
        [JsonPropertyName("city")]
        public string? City { get; set; }

        [JsonPropertyName("country")]
        public string? Country { get; set; }

        [JsonPropertyName("post_code")]
        public string? PostCode { get; set; }

        [JsonPropertyName("region_code")]
        public string? RegionCode { get; set; }

        [JsonPropertyName("address")]
        public string? Address { get; set; }

        public override string ToString() => $"{City}, {PostCode}, {RegionCode}, {Country}";
    }
    /// <summary>
    /// Represents a candidate social link.
    /// </summary>
    public sealed class SocialLink
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }

        public override string ToString() => Url ?? string.Empty;
    }

    /// <summary>
    /// Represents a candidate education entry.
    /// </summary>
    public sealed class EducationExperience
    {
        [JsonPropertyName("school_name")]
        public string? SchoolName { get; set; }

        [JsonPropertyName("degree")]
        public string? Degree { get; set; }

        [JsonPropertyName("field_of_study")]
        public string? FieldOfStudy { get; set; }

        [JsonPropertyName("grade_average")]
        public string? GradeAverage { get; set; }

        [JsonPropertyName("from")]
        public string? From { get; set; }

        [JsonPropertyName("to")]
        public string? To { get; set; }

        public override string ToString() => $"School: {this.SchoolName}, Degree: {this.Degree}, Field: {this.FieldOfStudy}";
    }

    /// <summary>
    /// Represents a candidate language skill entry.
    /// </summary>
    public sealed class LanguageSkill
    {
        [JsonPropertyName("spoken")]
        public string? Language { get; set; }

        [JsonPropertyName("fluent")]
        public bool? Fluent { get; set; }

        [JsonPropertyName("proficiency")]
        public string? Proficiency { get; set; }

        public override string ToString() => $"Language: {this.Language}, Fluent?: {this.Fluent}, Proficiency: {this.Proficiency}";
    }

    /// <summary>
    /// Represents a candidate work experience entry.
    /// </summary>
    public sealed class WorkExperience
    {
        [JsonPropertyName("job_title")]
        public string? JobTitle { get; set; }

        [JsonPropertyName("company")]
        public string? Company { get; set; }

        [JsonPropertyName("location")]
        public string? Location { get; set; }

        [JsonPropertyName("current")]
        public bool? CurrentlyWorkHere { get; set; }

        [JsonPropertyName("from")]
        public string? From { get; set; }

        [JsonPropertyName("to")]
        public string? To { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        public override string ToString() => $"Title: {this.JobTitle}, Company: {this.Company}, Location: {this.Location}, Current?: {CurrentlyWorkHere}, From: {From}, To: {To}, Desc: {Description}";
    }
}
