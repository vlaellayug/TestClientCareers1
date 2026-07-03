using Ph.BasePackage.Helpers;
using Ph.Rest;

namespace Ph.Beamery.Api
{
    /// <summary>
    /// Configuration for Beamery API connection and events settings.
    /// </summary>
    /// <remarks>
    /// Configure under <c>PhCreative:Beamery</c> in appsettings.json.
    /// </remarks>
    public class BeameryConfig : IRestConfig
    {
        /// <summary>
        /// Gets the name of the configuration section.
        /// </summary>
        public const string ConfigSectionName = "Beamery";

        /// <summary>
        /// Gets or sets the base URI for requests to the Beamery API.
        /// </summary>
        public Uri ApiBaseUri { get; set; } = UriHelper.EmptyUri;

        /// <summary>
        /// Gets or sets the Beamery API username.
        /// </summary>
        public string? Username { get; set; }

        /// <summary>
        /// Gets or sets the Beamery API password.
        /// </summary>
        public string? Password { get; set; }

        /// <summary>
        /// Gets the service name for logging purposes.
        /// </summary>
        public string ServiceName => "Beamery";

        /// <summary>
        /// Gets or sets the events-specific configuration.
        /// </summary>
        /// <remarks>
        /// Contains settings for event filtering, custom field mappings, and debug options.
        /// </remarks>
        public BeameryEventsConfig Events { get; set; } = new();
    }
}
