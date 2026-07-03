using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.Rest;

namespace Ph.Ats.Greenhouse
{
    /// <summary>
    /// Greenhouse Harvest API configuration
    /// </summary>
    /// <remarks>
    /// See https://developers.greenhouse.io/harvest.html
    /// </remarks>
    public sealed class HarvestConfig : IRestConfig, IApiKeyConfig
    {
        public const string ConfigSectionName = "Harvest";

        /// <summary>
        /// Gets the harvest API key / username
        /// </summary>
        public string? ApiKey { get; set; }

        public string ServiceName => "Harvest";

        public bool IsConfigured => !string.IsNullOrEmpty(this.ApiKey) && !this.ApiBaseUri.IsEmpty();

        /// <summary>
        /// Gets the base URL for requests to the Harvest API
        /// </summary>
        public Uri ApiBaseUri { get; set; } = UriHelper.EmptyUri;
    }
}
