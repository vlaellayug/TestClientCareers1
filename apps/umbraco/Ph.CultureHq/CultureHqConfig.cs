using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Helpers;
using Ph.Rest;

namespace Ph.CultureHq
{
    /// <summary>
    /// Configuration for the CultureHQ Trusted Partner Approved Stories API.
    /// </summary>
    /// <remarks>
    /// Configure under <c>PhCreative:CultureHq</c> in appsettings.json. The token is a
    /// server-to-server secret and must never reach client-side code.
    /// </remarks>
    public sealed class CultureHqConfig : IRestConfig
    {
        /// <summary>
        /// Gets the name of the configuration section (within <c>PhCreative</c>).
        /// </summary>
        public const string ConfigSectionName = "CultureHq";

        /// <summary>
        /// Gets or sets the base URL for the CultureHQ API (staging
        /// <c>https://staging-v2.culturehq.com</c>, production
        /// <c>https://app.culturehq.com</c>). Bound from the <c>BaseUrl</c> setting and
        /// surfaced to the REST client via <see cref="ApiBaseUri"/>.
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the trusted-partner Bearer token (secret).
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public string? Token { get; set; }

        /// <summary>
        /// Gets or sets the per-site CultureHQ organisation name (one careers site maps to
        /// one organisation). Sent as the <c>organization</c> request parameter.
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public string? Organization { get; set; }

        /// <summary>
        /// Gets the base API URI used for all requests, derived from <see cref="BaseUrl"/>.
        /// </summary>
        public Uri ApiBaseUri =>
            Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri) ? uri : UriHelper.EmptyUri;

        /// <summary>
        /// Gets the service name for logging purposes.
        /// </summary>
        public string ServiceName => "CultureHq";
    }
}
