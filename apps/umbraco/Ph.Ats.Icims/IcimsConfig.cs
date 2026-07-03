using Ph.Rest;

namespace Ph.Ats.Icims
{
    /// <summary>
    /// Configuration for the iCIMS ATS integration.
    /// </summary>
    public sealed class IcimsConfig : IRestConfig
    {
        /// <summary>
        /// The name of the section in appSettings (under "PhCreative").
        /// </summary>
        public const string ConfigSectionName = "Icims";

        /// <summary>
        /// Default iCIMS API host used to build the base URI from the <see cref="CustomerId"/>.
        /// </summary>
        public const string DefaultApiHost = "https://api.icims.com";

        public string ServiceName => "Icims";

        /// <summary>
        /// The iCIMS customer (tenant) identifier.
        /// </summary>
        public string CustomerId { get; set; } = string.Empty;

        /// <summary>
        /// Optional override for the base URL of the iCIMS API.
        /// When left blank, the URI is derived as <c>{DefaultApiHost}/customers/{CustomerId}</c>.
        /// </summary>
        public string? ApiBaseUriOverride { get; set; }

        /// <summary>
        /// Base URL of the iCIMS API. Derived from <see cref="CustomerId"/> unless <see cref="ApiBaseUriOverride"/> is set.
        /// </summary>
        public Uri ApiBaseUri =>
            !string.IsNullOrWhiteSpace(ApiBaseUriOverride)
                ? new Uri(ApiBaseUriOverride, UriKind.Absolute)
                : new Uri($"{DefaultApiHost.TrimEnd('/')}/customers/{CustomerId}", UriKind.Absolute);

        /// <summary>
        /// OAuth client-credentials authentication settings.
        /// </summary>
        public IcimsOAuthConfig OAuth { get; set; } = new IcimsOAuthConfig();

        /// <summary>
        /// Caps the number of concurrent <c>GET /jobs/{id}</c> requests issued during a fan-out fetch.
        /// </summary>
        public int MaxConcurrentRequests { get; set; } = 5;

        /// <summary>
        /// When set to a positive value, caps the number of jobs processed by <c>GetAllJobs</c>.
        /// Intended for local testing against tenants with hundreds of jobs — leave null/0 in production.
        /// </summary>
        public int? MaxJobsToFetch { get; set; }

        /// <summary>
        /// The comma-separated <c>fields</c> query parameter sent on the <c>GET /jobs/{id}</c> call.
        /// Lists every non-tenant-specific custom field iCIMS should return for a job requisition.
        /// Configured via <c>PhCreative:Icims:JobDetailFields</c>.
        /// </summary>
        public string JobDetailFields { get; set; } =
            "field28220,folder,jobtitle,hiretype,replacing,department,jobid,field28314,secondaryrecruiter,recruiter," +
            "hiringmanager,joblocation,positionlevel,positiontype,externalid,field28113,field28143,field28308,field28311," +
            "field28122,field28123,field28124,field28125,field28317,field29772,field29773,field29281,updateddate,field28380," +
            "overview,responsibilities,qualifications,field28408,field28433,field28224,field30453,field28396,field28516," +
            "field28564,field30761,field30762,field30765,field30768,additionallocations,field31030,field31031,jobtype," +
            "field31015,field31016,field31017";

        /// <summary>
        /// The portal slug used when listing jobs via <c>GET /search/portals/{Portal}</c>. Defaults to <c>Careers</c>.
        /// </summary>
        public string Portal { get; set; } = "Careers";

        /// <summary>
        /// Tenant-specific iCIMS field ids for the job-family taxonomy. Defaults match the DiDi
        /// sandbox tenant; production overrides these via <c>appsettings.Production.json</c>.
        /// </summary>
        public IcimsFieldMap FieldMap { get; set; } = new IcimsFieldMap();

        /// <summary>
        /// Returns the effective <c>fields</c> query parameter for <c>GET /jobs/{id}</c>, with the
        /// configured <see cref="IcimsFieldMap"/> ids appended (deduplicated, case-insensitive).
        /// </summary>
        public string GetEffectiveJobDetailFields()
        {
            var fields = (JobDetailFields ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            var seen = new HashSet<string>(fields, StringComparer.OrdinalIgnoreCase);

            foreach (var extra in FieldMap.GetAllFieldIds())
            {
                if (!string.IsNullOrWhiteSpace(extra) && seen.Add(extra))
                {
                    fields.Add(extra);
                }
            }

            return string.Join(",", fields);
        }
    }

    /// <summary>
    /// Tenant-specific iCIMS field ids for properties whose ids vary across the sandbox and
    /// production iCIMS tenants. Override via <c>PhCreative:Icims:FieldMap</c> in
    /// <c>appsettings.{Environment}.json</c>.
    /// </summary>
    public sealed class IcimsFieldMap
    {
        /// <summary>Job category. Sandbox: <c>field31015</c>. Production: <c>field31116</c>.</summary>
        public string JobCategory { get; set; } = "field31015";

        /// <summary>Job family. Sandbox: <c>field31016</c>. Production: <c>field31117</c>.</summary>
        public string JobFamily { get; set; } = "field31016";

        /// <summary>Sub job family. Sandbox: <c>field31017</c>. Production: <c>field31118</c>.</summary>
        public string SubJobFamily { get; set; } = "field31017";

        /// <summary>Enumerates all configured ids so they can be appended to <c>JobDetailFields</c>.</summary>
        public IEnumerable<string> GetAllFieldIds()
        {
            yield return JobCategory;
            yield return JobFamily;
            yield return SubJobFamily;
        }
    }

    /// <summary>
    /// OAuth client-credentials settings for iCIMS.
    /// </summary>
    /// <remarks>
    /// iCIMS issues a bearer token via POST https://login.icims.com/oauth/token with a JSON body of
    /// { client_id, client_secret, audience, grant_type: "client_credentials" }.
    /// </remarks>
    public sealed class IcimsOAuthConfig
    {
        /// <summary>
        /// The OAuth client ID issued by iCIMS.
        /// </summary>
        public string ClientId { get; set; } = string.Empty;

        /// <summary>
        /// The OAuth client secret issued by iCIMS.
        /// </summary>
        public string ClientSecret { get; set; } = string.Empty;

        /// <summary>
        /// The OAuth token endpoint. Defaults to the iCIMS login URL.
        /// </summary>
        public string OAuthUrl { get; set; } = "https://login.icims.com/oauth/token";

        /// <summary>
        /// The OAuth audience parameter. Defaults to the iCIMS API audience.
        /// </summary>
        public string Audience { get; set; } = "https://api.icims.com/v1/";

        /// <summary>
        /// The OAuth grant type. Always "client_credentials" for iCIMS.
        /// </summary>
        public string GrantType { get; set; } = "client_credentials";
    }
}
