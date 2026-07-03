using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Ph.Ats.SuccessFactors.Parsers;
using Ph.BasePackage.Core;

namespace Ph.Ats.SuccessFactors.Models
{
    // 1. Root Response
    public sealed class JobRequisitionResponse : ISapODataResponse<JobRequisition>
    {
        /// <summary>
        /// Gets the underlying SAP OData response data.
        /// </summary>
        [JsonPropertyName("d")]
        public SapWrapper<JobRequisition> Data { get; set; } = new();

        /// <summary>
        /// Gets a value indicating whether the response contains any job requisition results.
        /// </summary>
        [JsonIgnore]
        public bool HasResults => this.Data.HasResults;
    }

    /// <summary>
    /// The main job requisition entity model.
    /// </summary>
    /// <remarks>
    /// SAP data can change a lot, so these may need to be changed per integration
    /// </remarks>
    public sealed class JobRequisition : INewContent
    {
        /// <summary>
        /// The main unique ID
        /// </summary>
        [JsonPropertyName("jobReqId")]
        public required string JobReqId { get; set; }

        [JsonPropertyName("jobCode")]
        public string? JobCode { get; set; }

        [JsonPropertyName("country")]
        public required string Country { get; set; }

        [JsonPropertyName("createdDateTime")]
        [JsonConverter(typeof(SapODataDateConverter))]
        public DateTime CreatedDateTime { get; set; }

        [JsonPropertyName("lastModifiedDateTime")]
        [JsonConverter(typeof(SapODataNullableDateConverter))]
        public DateTime? LastModifiedDateTime { get; set; }

        [JsonPropertyName("departmentCode")]
        public string? DepartmentCode { get; set; }

        [JsonPropertyName("divisionCode")]
        public string? DivisionCode { get; set; }

        [JsonPropertyName("locationCode")]
        public string? LocationCode { get; set; }

        [JsonPropertyName("templateId")]
        public string? TemplateId { get; set; }

        [JsonPropertyName("appTemplateId")]
        public string? AppTemplateId { get; set; }

        [JsonPropertyName("templateName")]
        public string? TemplateName { get; set; }

        [JsonPropertyName("evergreen")]
        public bool Evergreen { get; set; }

        [JsonPropertyName("salRateType")]
        public string? SalRateType { get; set; }

        [JsonPropertyName("salaryMin")]
        public string? SalaryMin { get; set; }

        [JsonPropertyName("salaryMax")]
        public string? SalaryMax { get; set; }

        [JsonPropertyName("currency")]
        public string? Currency { get; set; }

        [JsonPropertyName("defaultLanguage")]
        public string? DefaultLanguage { get; set; }

        [JsonPropertyName("salaryComment")]
        public string? SalaryComment { get; set; }

        [JsonPropertyName("otherCompensation")]
        public string? OtherCompensation { get; set; }

        [JsonPropertyName("deleted")]
        public required string Deleted { get; set; }

        [JsonPropertyName("internalStatus")]
        public required string Status { get; set; }

        // --- Expanded Properties ---

        [JsonPropertyName("jobReqLocale")]
        public SapListWrapper<JobReqLocale> JobReqLocales { get; set; } = new();

        [JsonPropertyName("payType")]
        public SapListWrapper<PayTypeOption>? PayTypes { get; set; }

        // Simple Object expansions (Business Unit, Department, Division)
        [JsonPropertyName("businessUnit_obj")]
        public LocalizedObject? BusinessUnit { get; set; }

        [JsonPropertyName("department_obj")]
        public LocalizedObject? Department { get; set; }

        [JsonPropertyName("division_obj")]
        public LocalizedObject? Division { get; set; }

        // These filters can be anything...

        /// <summary>
        /// Filter is 1 country here (?)
        /// </summary>
        [JsonPropertyName("filter1")]
        public SapListWrapper<PicklistOption>? Filter1 { get; set; }

        /// <summary>
        /// In this case filter3 is employment type
        /// </summary>
        [JsonPropertyName("filter3")]
        public SapListWrapper<PicklistOption>? Filter3 { get; set; }

        /// <summary>
        /// This isn't populated in request but afterward manually
        /// </summary>
        [JsonIgnore]
        public string? EmploymentType { get; set; }

        /// <summary>
        /// In this case filter2 is job function
        /// </summary>
        [JsonPropertyName("filter2")]
        public SapListWrapper<PicklistOption>? Filter2 { get; set; }

        /// <summary>
        /// This isn't populated in request but afterward manually
        /// </summary>
        [JsonIgnore]
        public string? JobFunction { get; set; }

        // Complex Location Structure
        [JsonPropertyName("location_objlist")]
        public SapListWrapper<LocationObjWrapper>? Locations { get; set; }

        [JsonIgnore]
        [MemberNotNullWhen(returnValue: true, nameof(Locations))]
        public bool HasLocations => this.Locations != null && this.Locations.HasResults;

        /// <summary>
        /// Posting records across job boards (external and internal). Populated when
        /// <c>jobReqPostings</c> is included in the OData <c>$expand</c>. Used to determine
        /// whether the requisition is currently externally accepting applications — the
        /// requisition's own <c>internalStatus</c>/<c>status</c> only reflects administrative
        /// state, not posting state.
        /// </summary>
        [JsonPropertyName("jobReqPostings")]
        public SapListWrapper<JobRequisitionPosting>? JobReqPostings { get; set; }

        public string Identifier => this.JobReqId;

        public string Title => this.JobReqLocales.Results?.FirstOrDefault()?.JobTitle ?? this.JobReqLocales.Results?.FirstOrDefault()?.ExternalTitle ?? "No Title";

        public bool IsDeleted => this.Deleted.Equals("Deleted", StringComparison.OrdinalIgnoreCase);

        public override string ToString() => $"{JobReqId} - {JobReqLocales.Results?.FirstOrDefault()}, {Country}";
    }

    // 4. Component Classes

    /// <summary>
    /// Represents localized information for a job requisition.
    /// </summary>
    public sealed class JobReqLocale
    {
        [JsonPropertyName("jobReqLocalId")]
        public required string JobReqLocalId { get; set; }

        [JsonPropertyName("locale")]
        public required string Locale { get; set; }

        [JsonPropertyName("jobTitle")]
        public string? JobTitle { get; set; }

        [JsonPropertyName("externalTitle")]
        public string? ExternalTitle { get; set; }

        [JsonPropertyName("jobDescription")]
        public string? JobDescription { get; set; }

        [JsonPropertyName("externalJobDescription")]
        public string? ExternalJobDescription { get; set; }

        [JsonPropertyName("extJobDescFooter")]
        public string? ExternalFooter { get; set; }

        [JsonPropertyName("extJobDescHeader")]
        public string? ExternalHeader { get; set; }

        [JsonPropertyName("intJobDescFooter")]
        public string? InternalFooter { get; set; }

        [JsonPropertyName("intJobDescHeader")]
        public string? InternalHeader { get; set; }

        public override string ToString() => $"{JobTitle ?? ExternalTitle} ({Locale})";
    }

    public sealed class LocalizedObject
    {
        [JsonPropertyName("name_localized")]
        public string? NameLocalized { get; set; }

        public override string ToString() => NameLocalized ?? string.Empty;
    }

    public sealed class PayTypeOption
    {
        [JsonPropertyName("externalCode")]
        public string? ExternalCode { get; set; }

        public override string ToString() => ExternalCode ?? string.Empty;
    }

    // 5. Location Handling (Deep Nesting)

    /// <summary>
    /// Represents the wrapper inside "location_objlist" -> "results"
    /// </summary>
    public sealed class LocationObjWrapper
    {
        /// <summary>
        /// The location(s) value
        /// </summary>
        [JsonPropertyName("value")]
        public SapListWrapper<Location>? Value { get; set; }

        [JsonIgnore]
        [MemberNotNullWhen(returnValue: true, nameof(Value))]
        public bool HasLocations => this.Value != null && this.Value.HasResults;

        public override string ToString() => Value?.ToString() ?? "No Locations";
    }

    /// <summary>
    /// The location entity model which may include address details.
    /// </summary>
    public sealed class Location
    {
        [JsonPropertyName("externalCode")]
        public required string ExternalCode { get; set; }

        [JsonPropertyName("name")]
        public required string Name { get; set; }

        [JsonPropertyName("geozoneFlx")]
        public string? GeoZone { get; set; }

        [JsonPropertyName("locationGroup")]
        public string? LocationGroup { get; set; }

        [JsonPropertyName("addressNavDEFLT")]
        public LocationAddress? Address { get; set; }

        public override string ToString() => this.Name;
    }

    /// <summary>
    /// The address details for a <see cref="Location"/>."/>
    /// </summary>
    public sealed class LocationAddress
    {
        [JsonPropertyName("addressId")]
        public required string AddressId { get; set; }

        [JsonPropertyName("address1")]
        public string? Address1 { get; set; }

        [JsonPropertyName("address2")]
        public string? Address2 { get; set; }

        [JsonPropertyName("address3")]
        public string? Address3 { get; set; }

        [JsonPropertyName("address4")]
        public string? Address4 { get; set; }

        [JsonPropertyName("province")]
        public string? Province { get; set; }

        [JsonPropertyName("city")]
        public string? City { get; set; }

        /// <summary>
        /// Gets the state ID
        /// </summary>
        [JsonPropertyName("state")]
        public string? StateId { get; set; }

        /// <summary>
        /// Gets the state name (this needs to be post-populated as doesn't come back from API directly)
        /// </summary>
        [JsonIgnore]
        public string? State { get; set; }

        [JsonPropertyName("zipCode")]
        public string? ZipCode { get; set; }

        [JsonPropertyName("country")]
        public string? CountryCode { get; set; }

        public override string ToString() => $"{Address1}, {City}, {CountryCode}";
    }

    /// <summary>
    /// A single posting of a job requisition to a job board. Multiple postings exist per
    /// requisition (internal, external, agency, etc.). For "is the job currently accepting
    /// external applications?" check there is at least one entry with
    /// <see cref="BoardId"/> == "_external", a live <see cref="PostingStatus"/>,
    /// and <see cref="PostEndDate"/> either null or in the future.
    /// </summary>
    public sealed class JobRequisitionPosting
    {
        [JsonPropertyName("jobPostingId")]
        public string? JobPostingId { get; set; }

        [JsonPropertyName("boardId")]
        public string? BoardId { get; set; }

        /// <summary>
        /// Per SAP docs this is a numeric code (0..7) but the OData JSON output usually
        /// returns the human-readable label string ("Success", "Updated", "Expired", etc.).
        /// See <see cref="PostingStatusValues"/>.
        /// </summary>
        [JsonPropertyName("postingStatus")]
        public string? PostingStatus { get; set; }

        [JsonPropertyName("postStartDate")]
        [JsonConverter(typeof(SapODataNullableDateConverter))]
        public DateTime? PostStartDate { get; set; }

        [JsonPropertyName("postEndDate")]
        [JsonConverter(typeof(SapODataNullableDateConverter))]
        public DateTime? PostEndDate { get; set; }

        public override string ToString() => $"{BoardId} {PostingStatus} ({PostStartDate:yyyy-MM-dd}..{PostEndDate:yyyy-MM-dd})";
    }

    /// <summary>
    /// Well-known SAP <c>postingStatus</c> values. Numeric codes per the SAP OData framework;
    /// labels per what the OData JSON output actually emits. We match either form.
    /// </summary>
    public static class PostingStatusValues
    {
        public const string ExternalBoardId = "_external";

        // Numeric codes (1, 2, 6) and the labels we have seen / SAP docs reference.
        public static readonly HashSet<string> LiveValues = new(StringComparer.OrdinalIgnoreCase)
        {
            "1", "Posted", "Success",
            "2", "Updated",
            "6", "Reposted"
        };
    }
}