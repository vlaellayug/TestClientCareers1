using Ph.BasePackage.DataAnnotations;
using Ph.BasePackage.Helpers;
using Ph.Rest;

namespace Ph.Ats.Greenhouse
{
    /// <summary>
    /// Greenhouse JobBoard API config
    /// </summary>
    public sealed class GreenhouseConfig : IRestConfig, IApiKeyConfig
    {
        /// <summary>
        /// Gets the name in appSettings
        /// </summary>
        public const string ConfigSectionName = "Greenhouse";

        public string ServiceName => "Greenhouse";

        /// <summary>
        /// Gets the base URL for requests to the Job Board API
        /// </summary>
        [NotEmptyUri]
        public Uri ApiBaseUri { get; set; } = UriHelper.EmptyUri;

        /// <summary>
        /// Gets the API key required for applications
        /// </summary>
        public string? ApiKey { get; set; }

        /// <summary>
        /// Whether to map offices to locations
        /// </summary>
        public bool MapOffices { get; set; }
    }
}
