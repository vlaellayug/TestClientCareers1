using System.Text.Json.Serialization;
using Ph.BasePackage.Core;
using Ph.BasePackage.Models;

namespace Ph.Ats.SmartRecruiters.Models.Json.Posting
{
    // These are classes generated from JSON for the Posting API via https://jsonutils.com/

    // https://developers.smartrecruiters.com/docs/posting-api

    public abstract class CategoryEntity
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        public override string ToString() => string.Format("Id: {0}, Label: {1}", Id, Label);
    }

    public abstract class DescriptionField
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        public override string ToString() => string.Format("{0}\n\n{1}", Title, Text);
    }

    /// <summary>
    /// Represents the response that holds a list of postings
    /// </summary>
    public class PostingResponse
    {
        [JsonPropertyName("offset")]
        public int Offset { get; set; }

        [JsonPropertyName("limit")]
        public int Limit { get; set; }

        [JsonPropertyName("totalFound")]
        public int TotalFound { get; set; }

        [JsonPropertyName("content")]
        public List<Content> Postings { get; set; } = new List<Content>();

        public override string ToString() => string.Format("Total: {0}, Limit: {1}, Offset: {2}", Offset, Limit, TotalFound);
    }

    public class Company
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("identifier")]
        public string Identifier { get; set; } = string.Empty;

        public override string ToString() => string.Format("Name: {0}, Id: {1}", Name, Identifier);
    }

    public class Location
    {
        [JsonPropertyName("city")]
        public string City { get; set; } = string.Empty;

        [JsonPropertyName("region")]
        public string Region { get; set; } = string.Empty;

        [JsonPropertyName("country")]
        public string Country { get; set; } = string.Empty;

        [JsonPropertyName("address")]
        public string Address { get; set; } = string.Empty;

        [JsonPropertyName("postalCode")]
        public string PostalCode { get; set; } = string.Empty;

        [JsonPropertyName("remote")]
        public bool Remote { get; set; }

        /// <summary>
        /// Latitude of the location (has to be a string as it is sent as one)
        /// </summary>
        [JsonPropertyName("latitude")]
        public string? Latitude { get; set; }

        /// <summary>
        /// Latitude of the location (has to be a string as it is sent as one)
        /// </summary>
        [JsonPropertyName("longitude")]
        public string? Longitude { get; set; }

        [JsonPropertyName("fullLocation")]
        public string? FullLocation { get; set; }

        public override string ToString() => string.Format("{0},{1},{2} R: {3}", Country, Region, City, Remote);
    }

    public class CustomField
    {
        [JsonPropertyName("fieldId")]
        public string FieldId { get; set; } = string.Empty;

        [JsonPropertyName("fieldLabel")]
        public string FieldLabel { get; set; } = string.Empty;

        [JsonPropertyName("valueId")]
        public string ValueId { get; set; } = string.Empty;

        [JsonPropertyName("valueLabel")]
        public string ValueLabel { get; set; } = string.Empty;

        public override string ToString() => string.Format("{0}: {1}", FieldLabel, ValueLabel);
    }

    public class Creator
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("avatarUrl")]
        public string AvatarUrl { get; set; } = string.Empty;

        public override string ToString() => Name;
    }

    public class CompanyDescription : DescriptionField
    {
    }

    public class JobDescription : DescriptionField
    {
    }

    public class Qualifications : DescriptionField
    {
    }

    public class AdditionalInformation : DescriptionField
    {
    }

    public class Sections
    {
        [JsonPropertyName("companyDescription")]
        public CompanyDescription? CompanyDescription { get; set; }

        [JsonPropertyName("jobDescription")]
        public JobDescription? JobDescription { get; set; }

        [JsonPropertyName("qualifications")]
        public Qualifications? Qualifications { get; set; }

        [JsonPropertyName("additionalInformation")]
        public AdditionalInformation? AdditionalInformation { get; set; }

        [JsonPropertyName("videos")]
        public Videos? Videos { get; set; }
    }

    /// <summary>
    /// Represents the main job detail sections
    /// </summary>
    public class JobAd
    {
        [JsonPropertyName("sections")]
        public Sections? Sections { get; set; }
    }

    public class Department : CategoryEntity
    {
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
    }

    public class Industry : CategoryEntity
    {
    }

    public class Function : CategoryEntity
    {
    }

    public class ExperienceLevel : CategoryEntity
    {
    }

    public class TypeOfEmployment : CategoryEntity
    {
    }

    public class Videos
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("urls")]
        public List<string>? Urls { get; set; }
    }

    public class Language
    {
        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("labelNative")]
        public string LabelNative { get; set; } = string.Empty;

        public override string ToString() => string.Format("{0}:{1}", Code, Label);
    }

    /// <summary>
    /// Common content shared by both <see cref="Content"/> and <see cref="PostingDetail"/>
    /// </summary>
    public abstract class BaseContent
    {
        /// <summary>
        /// unique string id associated with the posting
        /// </summary>
        [JsonPropertyName("id")]
        public required string Id { get; set; } = string.Empty;

        /// <summary>
        /// name of a job associated with the posting
        /// </summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// universally unique string id associated with the posting
        /// </summary>
        [JsonPropertyName("uuid")]
        public string Uuid { get; set; } = string.Empty;

        /// <summary>
        /// job reference number
        /// </summary>
        [JsonPropertyName("refNumber")]
        public string RefNumber { get; set; } = string.Empty;

        /// <summary>
        /// id of a job ad
        /// </summary>
        [JsonPropertyName("jobAdId")]
        public string JobAdId { get; set; } = string.Empty;

        /// <summary>
        /// indicates whether posting is related to default job ad
        /// </summary>
        [JsonPropertyName("defaultJobAd")]
        public bool DefaultJobAd { get; set; }

        [JsonPropertyName("company")]
        public Company? Company { get; set; }

        [JsonPropertyName("location")]
        public Location? Location { get; set; }

        [JsonPropertyName("industry")]
        public Industry? Industry { get; set; }

        [JsonPropertyName("department")]
        public Department? Department { get; set; }

        [JsonPropertyName("function")]
        public Function? Function { get; set; }

        [JsonPropertyName("typeOfEmployment")]
        public TypeOfEmployment? TypeOfEmployment { get; set; }

        [JsonPropertyName("experienceLevel")]
        public ExperienceLevel? ExperienceLevel { get; set; }

        [JsonPropertyName("language")]
        public Language? Language { get; set; }

        [JsonPropertyName("visibility")]
        public string? Visibility { get; set; }

        /// <summary>
        /// indicates whether the posting is live or unpublished
        /// </summary>
        [JsonPropertyName("active")]
        public bool? Active { get; set; }

        /// <summary>
        /// date when a posting has been released
        /// </summary>
        [JsonPropertyName("releasedDate")]
        public DateTime ReleasedDate { get; set; }

        [JsonPropertyName("customField")]
        public List<CustomField> CustomFields { get; set; } = [];

        /// <summary>
        /// employee who created a posting
        /// </summary>
        [JsonPropertyName("creator")]
        public Creator? Creator { get; set; }

        public override string ToString() => string.Format("{0}: {1}", Id, Name);
    }

    /// <summary>
    /// Represents content for a listing posting
    /// </summary>
    public class Content : BaseContent
    {
        /// <summary>
        /// URL pointing endpoint with detailed information about the job - not to be confused with <see cref="RefNumber"/>
        /// </summary>
        [JsonPropertyName("ref")]
        public string Ref { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents a posting - https://developers.smartrecruiters.com/docs/objects#posting
    /// </summary>
    public class PostingDetail : BaseContent, INewContent
    {
        [JsonPropertyName("postingUrl")]
        public string PostingUrl { get; set; } = string.Empty;

        [JsonPropertyName("applyUrl")]
        public string ApplyUrl { get; set; } = string.Empty;

        [JsonPropertyName("referralUrl")]
        public string ReferralUrl { get; set; } = string.Empty;

        [JsonPropertyName("jobAd")]
        public JobAd? JobAd { get; set; }

        /// <summary>
        /// Gets the main identifier for this posting, which is <see cref="Id"/>"/>
        /// </summary>
        public string Identifier => Id;

        /// <summary>
        /// Gets the main title for this posting, which is <see cref="Name"/>
        /// </summary>
        public string Title => Name;

        public bool IsDeleted => false;
    }
}
