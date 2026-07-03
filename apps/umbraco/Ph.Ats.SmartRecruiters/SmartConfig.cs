using Ph.BasePackage.DataAnnotations;
using Ph.BasePackage.Helpers;
using Ph.Rest;

namespace Ph.Ats.SmartRecruiters
{
    /// <summary>
    /// SmartRecruiters configuration. See appSettings:PhCreative:SmartRecruiters
    /// </summary>
    public sealed class SmartConfig : IRestConfig, IApiKeyConfig
    {
        public const string ConfigSectionName = "SmartRecruiters";

        /// <summary>
        /// The X-SmartToken API key, when this is used
        /// </summary>
        public string? ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// The company identifier
        /// </summary>
        public string CompanyIdentifier { get; set; } = string.Empty;

        /// <summary>
        /// The API base URL
        /// </summary>
        [NotEmptyUri]
        public Uri ApiBaseUri { get; set; } = UriHelper.EmptyUri;

        /// <summary>
        /// The OAuth client ID
        /// </summary>
        public string ClientId { get; set; } = string.Empty;

        /// <summary>
        /// The OAuth secret
        /// </summary>
        public string ClientSecret { get; set; } = string.Empty;

        /// <summary>
        /// The name for logging etc.
        /// </summary>
        public string ServiceName => "SmartRecruiters";

        /// <summary>
        /// We get jobs in batches. This determines how many times we iterate over those batches. Reduce this figure to limit the number of jobs returned when testing.
        /// </summary>
        public int MaxIterations { get; set; } = 999;

        /// <summary>
        /// The min number of jobs to expect from the API in total. If the number is below this we abandon the import.
        /// </summary>
        public int MinExpectedJobs { get; set; } = 1;
    }
}
