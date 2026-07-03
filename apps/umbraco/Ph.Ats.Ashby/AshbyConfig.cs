using Ph.BasePackage.DataAnnotations;
using Ph.BasePackage.Helpers;
using Ph.Rest;

namespace Ph.Ats.Ashby
{
    /// <summary>
    /// Ashby ATS API config
    /// </summary>
    public sealed class AshbyConfig : IRestConfig, IApiKeyConfig
    {
        /// <summary>
        /// Gets the name in appSettings
        /// </summary>
        public const string ConfigSectionName = "Ashby";

        public string ServiceName => "Ashby";

        /// <summary>
        /// Gets the base URL for requests to the Ashby API
        /// </summary>
        [NotEmptyUri]
        public Uri ApiBaseUri { get; set; } = UriHelper.EmptyUri;

        /// <summary>
        /// Gets the API key
        /// </summary>
        public string? ApiKey { get; set; }

        /// <summary>
        /// Caps the number of concurrent jobPosting.info requests issued during a fan-out fetch.
        /// </summary>
        public int MaxConcurrentRequests { get; set; } = 5;

        /// <summary>
        /// When true (Development environment only), application submissions, application.info lookups,
        /// and survey submissions are short-circuited and logged instead of sent to Ashby. Reads are
        /// still hit live so the form renders against the real published form definition.
        /// Set in <c>appsettings.Local.json</c> when only a production API key is available.
        /// </summary>
        public bool DryRunSubmissions { get; set; }

        /// <summary>
        /// When set to a positive value, caps the number of postings processed by <c>GetAllJobs</c>.
        /// Intended for local testing against tenants with hundreds of jobs — leave null/0 in production.
        /// </summary>
        public int? MaxJobsToFetch { get; set; }
    }
}
