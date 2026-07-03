using Ph.BasePackage.DataAnnotations;
using Ph.BasePackage.Helpers;
using Ph.Rest;

namespace Ph.Ats.Lever
{
    /// <summary>
    /// Lever Configuration
    /// </summary>
    public class LeverConfig : IRestConfig
    {
        /// <summary>
        /// Gets the name in appSettings
        /// </summary>
        public const string ConfigSectionName = "Lever";

        /// <summary>
        /// Gets the name of the service that provides the data via the API
        /// </summary>
        public string ServiceName => "Lever";

        /// <summary>
        /// Gets the Lever Company identifier
        /// </summary>
        public string CompanyId { get; set; } = string.Empty;

        /// <summary>
        /// Gets the base URL for requests to the API
        /// </summary>
        [NotEmptyUri]
        public Uri ApiBaseUri { get; set; } = UriHelper.EmptyUri;

        /// <summary>
        /// Gets the maximum jobs to fetch
        /// </summary>
        public int JobsLimit { get; set; } = 9999;
    }
}
