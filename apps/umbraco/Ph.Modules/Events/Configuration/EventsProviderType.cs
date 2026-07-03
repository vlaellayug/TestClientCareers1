namespace Ph.Modules.Events.Configuration
{
    /// <summary>
    /// Defines the supported events provider types.
    /// </summary>
    public static class EventsProviderType
    {
        /// <summary>
        /// Umbraco-based events (default). Events are managed directly in Umbraco CMS.
        /// </summary>
        public const string Umbraco = "Umbraco";

        /// <summary>
        /// Beamery-based events. Events are fetched from the Beamery Attract API.
        /// </summary>
        public const string Beamery = "Beamery";

        /// <summary>
        /// Validates if a provider name is a known/supported provider.
        /// </summary>
        /// <param name="provider">The provider name to validate.</param>
        /// <returns>True if the provider is valid, false otherwise.</returns>
        public static bool IsValid(string? provider)
        {
            return provider?.Equals(Umbraco, StringComparison.OrdinalIgnoreCase) == true
                || provider?.Equals(Beamery, StringComparison.OrdinalIgnoreCase) == true;
        }
    }
}
