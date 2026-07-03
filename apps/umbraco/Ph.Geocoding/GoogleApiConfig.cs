using Ph.BasePackage.Configuration;
using Ph.Rest;

namespace Ph.Geocoding
{
    /// <summary>
    /// Configuration for the Google Geocoding API, bound to the shared "Google" config section.
    /// </summary>
    public sealed class GoogleApiConfig : IRestConfig
    {
        /// <summary>
        /// The configuration section the values are bound from (shared with <see cref="GoogleConfig"/>).
        /// </summary>
        public const string ConfigSectionName = GoogleConfig.ConfigSectionName;

        /// <summary>
        /// Gets the friendly name of the service (for logging)
        /// </summary>
        public string ServiceName => "Google Maps Geocoding";

        /// <summary>
        /// Gets or sets whether geocoding is enabled. Geocoding is a special-case feature that most
        /// integrations do not use, so it is off unless explicitly switched on.
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets the key used for the Geocoding API
        /// </summary>
        public string GeocodingApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Number of consecutive geocode failures after which the service stops attempting further geocoding
        /// for the rest of the run (a circuit breaker). Protects against hammering a down/misconfigured service
        /// with hundreds of doomed requests. A single success resets the counter. Set to 0 to disable the breaker.
        /// </summary>
        public int ConsecutiveFailureThreshold { get; set; } = 5;

        /// <summary>
        /// Gets whether geocoding is both enabled and configured (i.e. a key is present).
        /// </summary>
        public bool IsAvailable => Enabled && !string.IsNullOrWhiteSpace(GeocodingApiKey);

        /// <summary>
        /// Gets whether geocoding has been switched on but is missing its API key - a misconfiguration
        /// worth warning about.
        /// </summary>
        public bool IsEnabledButUnconfigured => Enabled && string.IsNullOrWhiteSpace(GeocodingApiKey);

        /// <summary>
        /// Gets the base API URL used for all requests
        /// </summary>
        /// <remarks>
        /// The Geocoding API v4 is served from a dedicated host (not the legacy Maps host).
        /// See https://developers.google.com/maps/documentation/geocoding/geocoding-v4-migrate
        /// </remarks>
        public Uri ApiBaseUri { get; } = new Uri("https://geocode.googleapis.com/");
    }
}
