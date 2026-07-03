using Microsoft.Extensions.Configuration;
using Ph.ConfigProviders.Services;

namespace Ph.ConfigProviders
{
    /// <summary>
    /// This is used to create the configuration source
    /// </summary>
    public sealed class DatabaseConfigurationSource : IConfigurationSource
    {
        private readonly string connectionString;
        private readonly string environment;
        private readonly string encryptionKey;

        /// <summary>
        /// Instantiates a new configuration source that uses the database
        /// </summary>
        /// <param name="connectionString">The DB connection string</param>
        /// <param name="environment">The environment name eg. Development</param>
        /// <param name="encryptionKey">The 32 byte key used to encrypt/decrypt database values</param>
        public DatabaseConfigurationSource(string connectionString, string environment, string encryptionKey)
        {
            this.connectionString = connectionString;
            this.environment = environment;
            this.encryptionKey = encryptionKey;
        }

        public IConfigurationProvider Build(IConfigurationBuilder builder)
        {
            DatabaseSettingsService databaseSettingsService = new(this.connectionString, this.environment, this.encryptionKey);

            return new DatabaseConfigurationProvider(databaseSettingsService);
        }
    }
}
