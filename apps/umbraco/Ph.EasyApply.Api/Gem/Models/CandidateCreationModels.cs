using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Ph.EasyApply.Api.Gem.Models
{
    /// <summary>
    /// Represents the JSON models used in the GEM API for candidates.
    /// </summary>

    public abstract class BaseCustomField
    {
        [JsonPropertyName("value")]
        public object? Value { get; set; }
    }

    public abstract class BaseDateInfo
    {
        [JsonPropertyName("start_date")]
        public string? StartDate { get; set; }

        [JsonPropertyName("end_date")]
        public string? EndDate { get; set; }
    }

    public abstract class BaseGemCandidate
    {
        [JsonPropertyName("first_name")]
        public string? FirstName { get; set; }

        [JsonPropertyName("last_name")]
        public string? LastName { get; set; }

        [JsonPropertyName("nickname")]
        public string? Nickname { get; set; }

        [JsonPropertyName("emails")]
        public List<Email> Emails { get; set; } = [];

        [JsonPropertyName("phone_number")]
        public string? PhoneNumber { get; set; }

        [JsonPropertyName("location")]
        public string? Location { get; set; }

        [JsonPropertyName("linked_in_handle")]
        public string? LinkedInHandle { get; set; }

        [JsonPropertyName("company")]
        public string? Company { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("school")]
        public string? School { get; set; }

        [JsonPropertyName("education_info")]
        public List<EducationInfo>? EducationInfo { get; set; }

        [JsonPropertyName("work_info")]
        public List<WorkInfo>? WorkInfo { get; set; }

        [JsonPropertyName("project_ids")]
        public List<string>? ProjectIds { get; set; }

        [JsonPropertyName("sourced_from")]
        public string? SourcedFrom { get; set; }

        public override string ToString() => $"{FirstName} {LastName} - {Emails.FirstOrDefault()?.EmailAddress}";
    }

    public class CustomFieldCreate : BaseCustomField
    {
        [JsonPropertyName("custom_field_id")]
        public required string CustomFieldId { get; set; }
    }

    public class CustomField : BaseCustomField
    {
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [JsonPropertyName("name")]
        public required string Name { get; set; }

        [JsonPropertyName("scope")]
        public required string Scope { get; set; } = string.Empty;

        [JsonPropertyName("project_id")]
        public string ProjectId { get; set; } = string.Empty;

        [JsonPropertyName("value_type")]
        public string ValueType { get; set; } = string.Empty;

        [JsonPropertyName("value_option_ids")]
        public List<string> ValueOptionIds { get; set; } = [];
    }

    public class EducationInfo : BaseDateInfo
    {
        [JsonPropertyName("school")]
        public string? School { get; set; }

        [JsonPropertyName("parsed_university")]
        public string? ParsedUniversity { get; set; }

        [JsonPropertyName("parsed_school")]
        public string? ParsedSchool { get; set; }

        [JsonPropertyName("field_of_study")]
        public string? FieldOfStudy { get; set; }

        [JsonPropertyName("parsed_major_1")]
        public string? ParsedMajor1 { get; set; }

        [JsonPropertyName("parsed_major_2")]
        public string? ParsedMajor2 { get; set; }

        [JsonPropertyName("degree")]
        public string? Degree { get; set; }
    }

    public class WorkInfo : BaseDateInfo
    {
        [JsonPropertyName("company")]
        public string? Company { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("work_start_date")]
        [Obsolete("Use StartDate instead")]
        public string? WorkStartDate { get => StartDate; set => StartDate = value; }

        [JsonPropertyName("work_end_date")]
        [Obsolete("Use EndDate instead")]
        public string? WorkEndDate { get => EndDate; set => EndDate = value; }

        [JsonPropertyName("is_current")]
        public bool? IsCurrent { get; set; }

        public override string ToString() => $"{Company} - {Title} {(IsCurrent == true ? "(Current)" : "")}";
    }

    public class Profile
    {
        [JsonPropertyName("network")]
        public string Network { get; set; } = string.Empty;

        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;

        public override string ToString() => $"{Network} {Url} {Username}";
    }

    public class DueDate
    {
        [JsonPropertyName("date")]
        public string Date { get; set; } = string.Empty;

        [JsonPropertyName("user_id")]
        public string UserId { get; set; } = string.Empty;

        [JsonPropertyName("note")]
        public string? Note { get; set; }
    }

    public class Email
    {
        [JsonPropertyName("email_address")]
        public required string EmailAddress { get; set; }

        [JsonPropertyName("is_primary")]
        public bool IsPrimary { get; set; }

        public override string ToString() => $"{EmailAddress} {(IsPrimary ? "(Primary)" : "")}";
    }

    public class GemCandidateCreate : BaseGemCandidate
    {
        [JsonPropertyName("created_by")]
        public string? CreatedBy { get; set; }

        [JsonPropertyName("profile_urls")]
        public List<string>? ProfileUrls { get; set; }

        [JsonPropertyName("custom_fields")]
        public List<CustomFieldCreate> CustomFields { get; set; } = [];

        [JsonPropertyName("autofill")]
        public bool Autofill { get; set; }
    }

    public class GemCandidate : BaseGemCandidate
    {
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [JsonPropertyName("created_at")]
        public int? CreatedAt { get; set; }

        [JsonPropertyName("created_by")]
        public required string CreatedBy { get; set; }

        [JsonPropertyName("last_updated_at")]
        public int? LastUpdatedAt { get; set; }

        [JsonPropertyName("candidate_greenhouse_id")]
        public string? CandidateGreenhouseId { get; set; }

        [JsonPropertyName("weblink")]
        public string? Weblink { get; set; }

        [JsonPropertyName("profiles")]
        public List<Profile> Profiles { get; set; } = [];

        [JsonPropertyName("custom_fields")]
        public List<CustomField> CustomFields { get; set; } = [];

        [JsonPropertyName("due_date")]
        public DueDate? DueDate { get; set; }

        [JsonPropertyName("gem_source")]
        public string GemSource { get; set; } = string.Empty;
    }
}