using Microsoft.Extensions.Configuration;
using Ph.ConfigProviders.Services;

namespace Ph.ConfigProviders
{
    /// <summary>
    /// Used to load configuration settings from the database
    /// </summary>
    /// <remarks>
    /// See https://learn.microsoft.com/en-us/dotnet/core/extensions/configuration-providers
    /// </remarks>
    public sealed class DatabaseConfigurationProvider : ConfigurationProvider
    {
        private readonly DatabaseSettingsService databaseSettingsService;

        /// <summary>
        /// Instantiates the service with the database service that does the CRUD operations
        /// </summary>
        /// <param name="databaseSettingsService">The database service</param>
        public DatabaseConfigurationProvider(DatabaseSettingsService databaseSettingsService)
        {
            this.databaseSettingsService = databaseSettingsService;
        }

        /// <summary>
        /// Loads the configuration
        /// </summary>
        public override void Load()
        {
            Data = this.databaseSettingsService.GetCurrentSettings().ToDictionary(static c => c.Id, static c => c.Value, StringComparer.OrdinalIgnoreCase);
        }
    }
}
