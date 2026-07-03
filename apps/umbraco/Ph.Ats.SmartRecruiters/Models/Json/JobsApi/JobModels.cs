using System.Text.Json.Serialization;
using Ph.BasePackage.Core;

namespace Ph.Ats.SmartRecruiters.Models.Json.JobsApi
{
    // https://developers.smartrecruiters.com/reference/job-api

    // https://developers.smartrecruiters.com/reference/jobsget-1

    public abstract class MethodBase
    {
        [JsonPropertyName("method")]
        public string Method { get; set; } = string.Empty;

        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        public override string ToString() => $"{Method}: {Url}";
    }

    public abstract class LabelBase
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        public override string ToString() => $"{Id}: {Label}\n";
    }

    public abstract class TitleBase
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        public override string ToString() => $"{Title}: {Text}";
    }

    public class Location
    {
        [JsonPropertyName("countryCode")]
        public string CountryCode { get; set; } = string.Empty;

        [JsonPropertyName("country")]
        public string Country { get; set; } = string.Empty;

        [JsonPropertyName("region")]
        public string Region { get; set; } = string.Empty;

        [JsonPropertyName("city")]
        public string City { get; set; } = string.Empty;

        [JsonPropertyName("postalCode")]
        public string PostalCode { get; set; } = string.Empty;

        [JsonPropertyName("address")]
        public string Address { get; set; } = string.Empty;

        [JsonPropertyName("remote")]
        public bool Remote { get; set; }

        [JsonPropertyName("latitude")]
        public string Latitude { get; set; } = string.Empty;

        [JsonPropertyName("longitude")]
        public string Longitude { get; set; } = string.Empty;

        public override string ToString() => $"{Country}, {Region}, {City}";
    }

    public class Details : MethodBase
    {
    }

    public class Actions
    {
        [JsonPropertyName("details")]
        public Details? Details { get; set; }

        [JsonPropertyName("hiringTeam")]
        public HiringTeam? HiringTeam { get; set; }

        [JsonPropertyName("publications")]
        public Publications? Publications { get; set; }

        [JsonPropertyName("positions")]
        public Positions? Positions { get; set; }

        [JsonPropertyName("applyOnWeb")]
        public ApplyOnWeb? ApplyOnWeb { get; set; }

        public override string ToString() => $"{Details}";
    }

    public class HiringTeam : MethodBase
    {
    }

    public class Publications : MethodBase
    {
    }

    public class Positions : MethodBase
    {
    }

    public class ApplyOnWeb : MethodBase
    {
    }

    public class Creator
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("firstName")]
        public string FirstName { get; set; } = string.Empty;

        [JsonPropertyName("lastName")]
        public string LastName { get; set; } = string.Empty;

        public override string ToString() => $"{FirstName} {LastName}";
    }

    public class Industry : LabelBase
    {
    }

    public class Function : LabelBase
    {
    }

    public class Department : LabelBase
    {
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
    }

    public class TypeOfEmployment : LabelBase
    {
    }

    public class ExperienceLevel : LabelBase
    {
    }

    public class EeoCategory : LabelBase
    {
    }

    public class CompanyDescription : TitleBase
    {
    }

    public class JobDescription : TitleBase
    {
    }

    public class Qualifications : TitleBase
    {
    }

    public class AdditionalInformation : TitleBase
    {
    }

    public class Videos
    {
        [JsonPropertyName("urls")]
        public List<string> Urls { get; set; } = [];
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

        public override string ToString() => $"{JobDescription?.Title}";
    }

    public class JobAd
    {
        [JsonPropertyName("sections")]
        public Sections? Sections { get; set; }

        [JsonPropertyName("language")]
        public Language? Language { get; set; }

        public override string ToString() => $"{Language} : {Sections}";
    }

    public class Value : LabelBase
    {
    }

    public class Property : LabelBase
    {
        [JsonPropertyName("value")]
        public Value? Value { get; set; }

        public override string ToString() => $"{Label}: {Value?.Label}";
    }

    public class JobDetail : INewContent, ISourceChangeSignal
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("refNumber")]
        public string RefNumber { get; set; } = string.Empty;

        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("createdOn")]
        public DateTime CreatedOn { get; set; }

        [JsonPropertyName("lastActivityOn")]
        public DateTime LastActivityOn { get; set; }

        [JsonPropertyName("location")]
        public Location? Location { get; set; }

        [JsonPropertyName("actions")]
        public Actions? Actions { get; set; }

        [JsonPropertyName("creator")]
        public Creator? Creator { get; set; }

        [JsonPropertyName("updatedOn")]
        public DateTime UpdatedOn { get; set; }

        [JsonPropertyName("postingStatus")]
        public string PostingStatus { get; set; } = string.Empty;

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

        [JsonPropertyName("eeoCategory")]
        public EeoCategory? EeoCategory { get; set; }

        [JsonPropertyName("jobAd")]
        public JobAd? JobAd { get; set; }

        [JsonPropertyName("properties")]
        public List<Property> Properties { get; set; } = [];

        public string Identifier => Id;

        public bool IsDeleted => false;

        /// <summary>
        /// Surfaces <see cref="UpdatedOn"/> as a UTC offset so the import pipeline can persist it on
        /// <c>AzureJob.SourceUpdatedAt</c> and skip detail fetches for unchanged jobs on subsequent runs.
        /// SmartRecruiters' Jobs API documents <c>updatedOn</c> in UTC; a default value falls through to
        /// <c>null</c> so a missing source timestamp is treated as "fetch detail".
        /// </summary>
        DateTimeOffset? ISourceChangeSignal.SourceUpdatedAt
        {
            get
            {
                if (UpdatedOn == default)
                {
                    return null;
                }

                return new DateTimeOffset(DateTime.SpecifyKind(UpdatedOn, DateTimeKind.Utc), TimeSpan.Zero);
            }
        }

        public override string ToString() => $"{RefNumber}: {Title}";
    }

    public class Language
    {
        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("labelNative")]
        public string LabelNative { get; set; } = string.Empty;

        public override string ToString() => $"{Label} {Code}";
    }

    public class Content
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("refNumber")]
        public string RefNumber { get; set; } = string.Empty;

        /// <summary>
        /// CREATED SOURCING FILLED INTERVIEW OFFER CANCELLED ON_HOLD OTHER
        /// </summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("createdOn")]
        public DateTime CreatedOn { get; set; }

        [JsonPropertyName("updatedOn")]
        public DateTime UpdatedOn { get; set; }

        [JsonPropertyName("lastActivityOn")]
        public DateTime LastActivityOn { get; set; }

        [JsonPropertyName("location")]
        public Location? Location { get; set; }

        [JsonPropertyName("language")]
        public Language? Language { get; set; }

        /// <summary>
        /// PUBLIC INTERNAL NOT_PUBLISHED PRIVATE
        /// </summary>
        [JsonPropertyName("postingStatus")]
        public string PostingStatus { get; set; } = string.Empty;

        [JsonPropertyName("actions")]
        public Actions? Actions { get; set; }
        public override string ToString() => $"{Id}: {Title}";

    }

    public class JobsResponse
    {
        [JsonPropertyName("totalFound")]
        public int TotalFound { get; set; }

        [JsonPropertyName("offset")]
        public int Offset { get; set; }

        [JsonPropertyName("limit")]
        public int Limit { get; set; }

        [JsonPropertyName("nextPageId")]
        public string NextPageId { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public List<Content> Content { get; set; } = [];
    }
}
