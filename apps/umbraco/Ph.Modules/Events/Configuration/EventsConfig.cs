namespace Ph.Modules.Events.Configuration
{
    /// <summary>
    /// Configuration for the Events module.
    /// </summary>
    public sealed class EventsConfig
    {
        /// <summary>
        /// Gets the name of the configuration section.
        /// </summary>
        public const string ConfigSectionName = "Events";

        /// <summary>
        /// Gets or sets the events provider name.
        /// Valid options: "Umbraco", "Beamery".
        /// Defaults to "Umbraco".
        /// </summary>
        public string Provider { get; set; } = EventsProviderType.Umbraco;

        /// <summary>
        /// Gets or sets whether development mode is enabled.
        /// When true, all provider content types are visible in the backoffice,
        /// and the API supports a <c>provider</c> query parameter to switch between providers at runtime.
        /// The <see cref="Provider"/> setting still determines the default/primary provider.
        /// </summary>
        public bool DevelopmentMode { get; set; }

        /// <summary>
        /// Gets or sets the content type configurations for each provider.
        /// Key is the provider name, value contains the content types to hide when that provider is NOT active.
        /// </summary>
        public Dictionary<string, ProviderContentTypesConfig> ProviderContentTypes { get; set; } = new();

        /// <summary>
        /// Gets whether the specified provider is currently active.
        /// </summary>
        /// <param name="providerName">The provider name to check (use <see cref="EventsProviderType"/> constants).</param>
        /// <returns>True if the specified provider is the active provider.</returns>
        public bool IsProvider(string providerName)
        {
            return Provider.Equals(providerName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Gets the content type config for the active provider.
        /// </summary>
        public ProviderContentTypesConfig? GetActiveProviderConfig()
        {
            return ProviderContentTypes.TryGetValue(Provider, out var config) ? config : null;
        }

        /// <summary>
        /// Gets content type configs for all non-active providers (to hide their content types).
        /// </summary>
        public IEnumerable<ProviderContentTypesConfig> GetInactiveProviderConfigs()
        {
            return ProviderContentTypes
                .Where(kvp => !kvp.Key.Equals(Provider, StringComparison.OrdinalIgnoreCase))
                .Select(kvp => kvp.Value);
        }
    }
}
