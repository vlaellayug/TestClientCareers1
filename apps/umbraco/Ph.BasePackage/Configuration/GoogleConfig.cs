namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Configuration for Google Services
    /// </summary>
    /// <remarks>These are defaults that will be overriden by anything in appSettings.json</remarks>
    public sealed class GoogleConfig
    {
        public const string ConfigSectionName = "Google";

        /// <summary>
        /// Gets the Google Maps API key
        /// </summary>
        public string MapsApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets whether the Google Maps API key has been provided
        /// </summary>
        public bool HasMapsApiKey => !string.IsNullOrEmpty(this.MapsApiKey);
    }
}
