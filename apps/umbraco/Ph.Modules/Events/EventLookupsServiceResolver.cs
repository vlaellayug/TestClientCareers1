using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Modules.Events.Beamery;
using Ph.Modules.Events.Configuration;
using Ph.Modules.Events.Umbraco;

namespace Ph.Modules.Events
{
    /// <summary>
    /// Default implementation of <see cref="IEventLookupsServiceResolver"/> that resolves
    /// event lookups services based on configuration and optional runtime provider selection.
    /// </summary>
    public class EventLookupsServiceResolver : IEventLookupsServiceResolver
    {
        private readonly IOptions<EventsConfig> eventsConfig;
        private readonly IServiceProvider serviceProvider;
        private readonly IHostEnvironment hostEnvironment;
        private readonly ILogger<EventLookupsServiceResolver> logger;

        public EventLookupsServiceResolver(
            IOptions<EventsConfig> eventsConfig,
            IServiceProvider serviceProvider,
            IHostEnvironment hostEnvironment,
            ILogger<EventLookupsServiceResolver> logger)
        {
            this.eventsConfig = eventsConfig;
            this.serviceProvider = serviceProvider;
            this.hostEnvironment = hostEnvironment;
            this.logger = logger;
        }

        /// <inheritdoc />
        public IEventLookupsService GetService(string? providerName = null)
        {
            var config = this.eventsConfig.Value;
            var effectiveProvider = config.Provider;

            // Development mode only works in non-production environments (Development, UAT, etc.)
            var isDevelopmentModeActive = config.DevelopmentMode && !this.hostEnvironment.IsProduction();

            if (!string.IsNullOrWhiteSpace(providerName))
            {
                if (!isDevelopmentModeActive)
                {
                    // Provider parameter specified but development mode not active
                    this.logger.LogDebug(
                        "Events provider query parameter '{RequestedProvider}' ignored - DevelopmentMode is disabled or running in Production environment",
                        providerName);
                }
                else if (!EventsProviderType.IsValid(providerName))
                {
                    // Invalid provider name in development mode
                    this.logger.LogWarning(
                        "Invalid events provider '{RequestedProvider}' requested. Valid values: {ValidProviders}. Using default provider '{DefaultProvider}'",
                        providerName,
                        $"{EventsProviderType.Umbraco}, {EventsProviderType.Beamery}",
                        config.Provider);
                }
                else
                {
                    // Valid provider selection in development mode
                    effectiveProvider = providerName;
                    this.logger.LogDebug(
                        "Development mode: Using events provider '{EffectiveProvider}' (requested via query parameter)",
                        effectiveProvider);
                }
            }

            return GetServiceForProvider(effectiveProvider);
        }

        private IEventLookupsService GetServiceForProvider(string provider)
        {
            return provider.Equals(EventsProviderType.Beamery, StringComparison.OrdinalIgnoreCase)
                ? this.serviceProvider.GetRequiredService<BeameryEventsService>()
                : this.serviceProvider.GetRequiredService<EventsService>();
        }
    }
}
