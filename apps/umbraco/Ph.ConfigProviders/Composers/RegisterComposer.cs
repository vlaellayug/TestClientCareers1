using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Configuration;
using Ph.ConfigProviders.Sections;
using Ph.ConfigProviders.Services;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Infrastructure.Persistence;

namespace Ph.ConfigProviders.Composers
{
    public sealed class RegisterComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Sections().Append<ConfigSection>();

            builder.Services.AddScoped<IDatabaseFileSettingsService>(sp =>
            {
                var databaseFactory = sp.GetRequiredService<IUmbracoDatabaseFactory>();
                var environment = sp.GetRequiredService<IWebHostEnvironment>();
                var encryptionKey = Environment.GetEnvironmentVariable(DatabaseSettingsConfig.EncryptionKeyName) ??
                    throw new InvalidOperationException($"The encryption key {DatabaseSettingsConfig.EncryptionKeyName} was not found");

                return new DatabaseSettingsService(
                    databaseFactory.ConnectionString ?? throw new InvalidOperationException("No database connection string found"),
                    environment.EnvironmentName,
                    encryptionKey);
            });
        }
    }
}
