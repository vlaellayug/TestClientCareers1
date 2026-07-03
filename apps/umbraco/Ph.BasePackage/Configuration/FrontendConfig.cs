using Ph.BasePackage.DataAnnotations;
using Ph.BasePackage.Helpers;

namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Configuration for the Frontend site
    /// </summary>
    /// <remarks>These are defaults that will be overridden by anything in appSettings.json</remarks>
    public class FrontendConfig
    {
        public const string ConfigSectionName = "Frontend";

        /// <summary>
        /// Gets the base URL of the frontend site
        /// </summary>
        [NotEmptyUri]
        public Uri BaseUrl { get; set; } = UriHelper.EmptyUri;

        /// <summary>
        /// Gets the Preview secret key (must be at least 256 bits for HMAC-SHA256)
        /// </summary>
        public string PreviewSecretKey { get; set; } = string.Empty;

    }
}
