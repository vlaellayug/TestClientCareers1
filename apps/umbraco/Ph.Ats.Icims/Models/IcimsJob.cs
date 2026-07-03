using System.Text.Json;
using System.Text.Json.Serialization;
using Ph.BasePackage.Core;

namespace Ph.Ats.Icims.Models
{
    /// <summary>
    /// A single iCIMS job requisition as returned by <c>GET {Base_URL}/jobs/{id}?fields=...</c>.
    /// </summary>
    /// <remarks>
    /// The shape mirrors the DiDi sandbox custom-field map. Property names use C#-friendly aliases
    /// (e.g. <see cref="LegalEntity"/>) but the JSON property names remain as iCIMS sends them
    /// (e.g. <c>field28113</c>). Field-id concept-to-name mappings:
    /// <list type="bullet">
    ///   <item><c>field28113</c> — Legal entity</item>
    ///   <item><c>field28122</c>..<c>field29773</c> — T0–T6 organisational hierarchy</item>
    ///   <item><c>field28220</c> — Employee class (Regular/Intern/Contractor/Temporary)</item>
    ///   <item><c>field28224</c> — Job type (Hire/Pipeline/Immigration)</item>
    ///   <item><c>field29281</c> — Background check required (Yes/No)</item>
    ///   <item><c>field28380</c> — About the company</item>
    ///   <item><c>field28408</c> — Why you'll love working here</item>
    ///   <item><c>field28433</c> — EEO statement</item>
    ///   <item><c>field28314/28396/28516/28564/30453</c> — Stakeholder relations</item>
    ///   <item><c>field31015/31016/31017</c> — Job category / family / sub-family (sandbox)</item>
    /// </list>
    /// </remarks>
    public sealed class IcimsJob : INewContent, ISourceChangeSignal
    {
        // --- Administrative & status fields ----------------------------------

        /// <summary>iCIMS job id (numeric, e.g. <c>10349</c>). Used as <see cref="Identifier"/>.</summary>
        public long Id { get; set; }

        /// <summary>Public-facing job-id string (e.g. <c>"2023-10349"</c>).</summary>
        [JsonPropertyName("jobid")]
        public string? JobIdRef { get; set; }

        /// <summary>Public name of the requisition.</summary>
        [JsonPropertyName("jobtitle")]
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>Approval status / folder (e.g. <c>{"id":"D31001","value":"Approved"}</c>).</summary>
        [JsonPropertyName("folder")]
        public IcimsListNode? Folder { get; set; }

        /// <summary>Hire type (New / Replacement).</summary>
        [JsonPropertyName("hiretype")]
        public IcimsListNode? HireType { get; set; }

        /// <summary>SuccessFactors replacement-position code.</summary>
        [JsonPropertyName("replacing")]
        public string? Replacing { get; set; }

        /// <summary>Confidential-hiring flag, surfaced as a ListNode.</summary>
        [JsonPropertyName("department")]
        public IcimsListNode? Department { get; set; }

        /// <summary>Mapped SuccessFactors position code.</summary>
        [JsonPropertyName("externalid")]
        public string? ExternalId { get; set; }

        /// <summary>
        /// Last-modified timestamp. iCIMS emits this as <c>"yyyy-MM-dd hh:mm tt"</c>
        /// (e.g. <c>"2025-04-30 08:05 AM"</c>); the <see cref="IcimsDateTimeOffsetConverter"/>
        /// parses it (assumed UTC) on read.
        /// </summary>
        [JsonPropertyName("updateddate")]
        [JsonConverter(typeof(IcimsDateTimeOffsetConverter))]
        public DateTimeOffset? UpdatedDate { get; set; }

        /// <summary>
        /// Creation timestamp. iCIMS emits this as <c>"yyyy-MM-dd hh:mm tt"</c>
        /// (e.g. <c>"2025-04-30 08:05 AM"</c>); the <see cref="IcimsDateTimeOffsetConverter"/>
        /// parses it (assumed UTC) on read.
        /// </summary>
        [JsonPropertyName("createddate")]
        [JsonConverter(typeof(IcimsDateTimeOffsetConverter))]
        public DateTimeOffset? CreatedDate { get; set; }

        // --- Organisational hierarchy (T0–T6) --------------------------------

        /// <summary>Legal entity.</summary>
        [JsonPropertyName("field28113")]
        public IcimsCompanyRef? LegalEntity { get; set; }

        /// <summary>T0 — International business group.</summary>
        [JsonPropertyName("field28122")]
        public IcimsCompanyRef? HierarchyT0 { get; set; }

        /// <summary>T1 — Country / regional entity.</summary>
        [JsonPropertyName("field28123")]
        public IcimsCompanyRef? HierarchyT1 { get; set; }

        /// <summary>T2 — Division.</summary>
        [JsonPropertyName("field28124")]
        public IcimsCompanyRef? HierarchyT2 { get; set; }

        /// <summary>T3 — Sub-division.</summary>
        [JsonPropertyName("field28125")]
        public IcimsCompanyRef? HierarchyT3 { get; set; }

        /// <summary>T4 — Functional department.</summary>
        [JsonPropertyName("field28317")]
        public IcimsCompanyRef? HierarchyT4 { get; set; }

        /// <summary>T5 — Sub-department.</summary>
        [JsonPropertyName("field29772")]
        public IcimsCompanyRef? HierarchyT5 { get; set; }

        /// <summary>T6 — Individual team.</summary>
        [JsonPropertyName("field29773")]
        public IcimsCompanyRef? HierarchyT6 { get; set; }

        // --- Custom job attributes & categorisation --------------------------

        /// <summary>Employee class (Regular / Intern / Contractor / Temporary).</summary>
        [JsonPropertyName("field28220")]
        public IcimsListNode? EmployeeClass { get; set; }

        /// <summary>Job type (Hire / Pipeline / Immigration).</summary>
        [JsonPropertyName("field28224")]
        public IcimsListNode? JobType { get; set; }

        /// <summary>Whether a background check is required ("Yes" / "No").</summary>
        [JsonPropertyName("field29281")]
        public string? BackgroundCheckRequired { get; set; }

        /// <summary>
        /// FLSA exemption classification (US requisitions). DiDi's iCIMS tenant returns this as a
        /// list-node (<c>{ id, value, formattedvalue }</c>, e.g. <c>{ "C8712", "Non-Exempt", "Non-Exempt" }</c>),
        /// not a raw string — even though the iCIMS field name (<c>jobtype</c>) is shared with the legacy
        /// scalar shape used by some other tenants.
        /// </summary>
        [JsonPropertyName("jobtype")]
        public IcimsListNode? FlsaStatus { get; set; }

        /// <summary>Position level (e.g. <c>C7</c>).</summary>
        [JsonPropertyName("positionlevel")]
        public IcimsListNode? PositionLevel { get; set; }

        /// <summary>Position type (e.g. <c>Junior</c>).</summary>
        [JsonPropertyName("positiontype")]
        public IcimsListNode? PositionType { get; set; }

        // --- Stakeholders ----------------------------------------------------

        /// <summary>Primary hiring manager.</summary>
        [JsonPropertyName("hiringmanager")]
        public IcimsPersonRef? HiringManager { get; set; }

        /// <summary>Secondary hiring manager.</summary>
        [JsonPropertyName("field28564")]
        public IcimsPersonRef? SecondaryHiringManager { get; set; }

        /// <summary>Primary recruiter.</summary>
        [JsonPropertyName("recruiter")]
        public IcimsPersonRef? Recruiter { get; set; }

        /// <summary>Recruiting manager.</summary>
        [JsonPropertyName("secondaryrecruiter")]
        public IcimsPersonRef? SecondaryRecruiter { get; set; }

        /// <summary>Local HR business partner.</summary>
        [JsonPropertyName("field28314")]
        public IcimsPersonRef? LocalHrbp { get; set; }

        /// <summary>Head HR business partner (approving headcount authority).</summary>
        [JsonPropertyName("field30453")]
        public IcimsPersonRef? HeadHrbp { get; set; }

        /// <summary>Talent-acquisition coordinator.</summary>
        [JsonPropertyName("field28396")]
        public IcimsPersonRef? TalentAcquisitionCoordinator { get; set; }

        /// <summary>Assigned sourcer.</summary>
        [JsonPropertyName("field28516")]
        public IcimsPersonRef? AssignedSourcer { get; set; }

        // --- Geographic location ---------------------------------------------

        /// <summary>Primary job location.</summary>
        [JsonPropertyName("joblocation")]
        public IcimsJobLocation? JobLocation { get; set; }

        /// <summary>Additional postable locations.</summary>
        [JsonPropertyName("additionallocations")]
        public List<IcimsAdditionalLocation>? AdditionalLocations { get; set; }

        // --- Descriptive / rich-text content ---------------------------------

        /// <summary>About-the-company HTML block.</summary>
        [JsonPropertyName("field28380")]
        public string? AboutCompanyHtml { get; set; }

        /// <summary>Role overview HTML.</summary>
        [JsonPropertyName("overview")]
        public string? OverviewHtml { get; set; }

        /// <summary>Responsibilities HTML.</summary>
        [JsonPropertyName("responsibilities")]
        public string? ResponsibilitiesHtml { get; set; }

        /// <summary>Qualifications HTML.</summary>
        [JsonPropertyName("qualifications")]
        public string? QualificationsHtml { get; set; }

        /// <summary>Why-you'll-love-working-here HTML.</summary>
        [JsonPropertyName("field28408")]
        public string? PerksHtml { get; set; }

        /// <summary>EEO statement / compliance disclaimer HTML.</summary>
        [JsonPropertyName("field28433")]
        public string? EeoStatementHtml { get; set; }

        // --- Brazil APDATA-specific ------------------------------------------

        /// <summary>APDATA: punch-control details.</summary>
        [JsonPropertyName("field30761")]
        public string? ApdataPunchControl { get; set; }

        /// <summary>APDATA: eligible to time-sheet control.</summary>
        [JsonPropertyName("field30762")]
        public string? ApdataTimeSheetEligible { get; set; }

        /// <summary>APDATA: work hours.</summary>
        [JsonPropertyName("field30765")]
        public string? ApdataWorkHours { get; set; }

        /// <summary>APDATA: monthly workload hours.</summary>
        [JsonPropertyName("field30768")]
        public string? ApdataMonthlyWorkload { get; set; }

        // --- Job family & category (tenant-specific field ids — see IcimsFieldMap) ----

        /// <summary>
        /// Job category. The iCIMS field id is tenant-specific (sandbox <c>field31015</c>,
        /// production <c>field31116</c>) and resolved at fetch time from <c>IcimsFieldMap</c>
        /// via <see cref="ExtraFields"/>. Not bound by name during deserialisation.
        /// </summary>
        [JsonIgnore]
        public string? JobCategory { get; set; }

        /// <summary>
        /// Job family. Tenant-specific (sandbox <c>field31016</c>, production <c>field31117</c>);
        /// populated from <see cref="ExtraFields"/> via <c>IcimsFieldMap</c>.
        /// </summary>
        [JsonIgnore]
        public string? JobFamily { get; set; }

        /// <summary>
        /// Sub job family. Tenant-specific (sandbox <c>field31017</c>, production <c>field31118</c>);
        /// populated from <see cref="ExtraFields"/> via <c>IcimsFieldMap</c>.
        /// </summary>
        [JsonIgnore]
        public string? SubJobFamily { get; set; }

        /// <summary>
        /// Catch-all for JSON properties not bound to a strongly-typed property — used to capture
        /// tenant-specific custom-field ids (e.g. the job-family taxonomy whose ids differ between
        /// the sandbox and production iCIMS tenants). Resolved into <see cref="JobCategory"/>,
        /// <see cref="JobFamily"/> and <see cref="SubJobFamily"/> by <c>IcimsJobBoardService</c>
        /// post-fetch.
        /// </summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? ExtraFields { get; set; }

        /// <summary>Requisition id (sandbox: <c>field31030</c>).</summary>
        [JsonPropertyName("field31030")]
        public string? RequisitionId { get; set; }

        /// <summary>Link to update (sandbox: <c>field31031</c>).</summary>
        [JsonPropertyName("field31031")]
        public string? LinkToUpdate { get; set; }

        // --- Other catch-all custom fields seen on sandbox responses ---------

        /// <summary>Stringly-typed value seen in sandbox responses (e.g. <c>"116 - Risk Control Ops"</c>).</summary>
        [JsonPropertyName("field28311")]
        public string? Field28311 { get; set; }

        /// <summary>ListNode value, e.g. <c>{"id":"28150","value":"17 - Others"}</c>.</summary>
        [JsonPropertyName("field28143")]
        public IcimsListNode? Field28143 { get; set; }

        /// <summary>ListNode value, e.g. <c>{"id":"28197","value":"177 - Financing"}</c>.</summary>
        [JsonPropertyName("field28308")]
        public IcimsListNode? Field28308 { get; set; }

        // --- HATEOAS links + portal URL --------------------------------------

        [JsonPropertyName("links")]
        public List<IcimsLink>? Links { get; set; }

        /// <summary>The candidate-facing portal URL — copied across from the search-result entry.</summary>
        [JsonIgnore]
        public string? PortalUrl { get; set; }

        // --- INewContent surface --------------------------------------------

        [JsonIgnore]
        public string Identifier
        {
            get => Id.ToString();
            set
            {
                if (long.TryParse(value, out var parsed))
                {
                    Id = parsed;
                }
            }
        }

        [JsonIgnore]
        public string Title
        {
            get => JobTitle;
            set => JobTitle = value;
        }

        [JsonIgnore]
        public bool IsDeleted { get; set; }

        [JsonIgnore]
        DateTimeOffset? ISourceChangeSignal.SourceUpdatedAt => UpdatedDate;
    }
}
