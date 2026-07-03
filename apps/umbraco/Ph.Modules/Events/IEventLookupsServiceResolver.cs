namespace Ph.Modules.Events
{
    /// <summary>
    /// Resolves the appropriate <see cref="IEventLookupsService"/> implementation based on provider selection.
    /// </summary>
    /// <remarks>
    /// <para>
    /// In normal operation, this resolver returns the service configured via <c>PhCreative:Events:Provider</c>.
    /// </para>
    /// <para>
    /// When <c>DevelopmentMode</c> is enabled, callers can request a specific provider by name,
    /// allowing runtime switching between providers for testing purposes.
    /// </para>
    /// </remarks>
    public interface IEventLookupsServiceResolver
    {
        /// <summary>
        /// Gets the event lookups service for the specified provider.
        /// </summary>
        /// <param name="providerName">
        /// Optional provider name. When null or empty, returns the default configured provider.
        /// In development mode, valid values are "Umbraco" or "Beamery".
        /// </param>
        /// <returns>The event lookups service for the requested provider.</returns>
        IEventLookupsService GetService(string? providerName = null);
    }
}
