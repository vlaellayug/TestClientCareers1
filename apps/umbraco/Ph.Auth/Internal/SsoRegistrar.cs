using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Auth.Configuration;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.BackOffice.Security;
using Umbraco.Cms.Web.Common.Security;

namespace Ph.Auth.Internal
{
    /// <summary>
    /// Shared registration helpers used by every concrete SSO provider extension. Keeps the
    /// boilerplate (config binding, options registration, scheme wiring) in one place so each
    /// provider file only has to declare the IdP-specific <c>AddXxx</c> handler call.
    /// </summary>
    internal static class SsoRegistrar
    {
        /// <summary>
        /// Registers a back-office SSO provider. Binds the provider section to a named
        /// <see cref="SsoProviderOptions"/>, wires the shared
        /// <see cref="BackOfficeSsoProviderOptionsConfigurator"/>, and invokes
        /// <paramref name="configureScheme"/> to register the actual ASP.NET auth handler.
        /// </summary>
        /// <param name="builder">The Umbraco builder.</param>
        /// <param name="configuration">Application configuration.</param>
        /// <param name="schemeName">The Umbraco external login scheme name (without the <c>Umbraco.</c> prefix).</param>
        /// <param name="configSectionKey">The configuration section that holds this provider's settings.</param>
        /// <param name="configureScheme">Callback that registers the IdP-specific OAuth/OIDC handler.</param>
        /// <param name="onAutoLinking">Optional hook invoked when a back-office user is auto-linked.</param>
        /// <param name="onExternalLogin">Optional sign-in gate (replaces the default email-domain check).</param>
        public static IUmbracoBuilder RegisterBackOfficeProvider(
            IUmbracoBuilder builder,
            IConfiguration configuration,
            string schemeName,
            string configSectionKey,
            Action<BackOfficeAuthenticationBuilder, string, string, IConfiguration> configureScheme,
            Func<ILoggerFactory, Action<BackOfficeIdentityUser, ExternalLoginInfo>>? onAutoLinkingFactory = null,
            Func<ILoggerFactory, Func<BackOfficeIdentityUser, ExternalLoginInfo, bool>>? onExternalLoginFactory = null)
        {
            builder.Services
                .AddOptions<SsoProviderOptions>(schemeName)
                .Bind(configuration.GetSection(configSectionKey));

            RegisterReservedCallbackPath(builder.Services, configuration, configSectionKey);

            // Register the configurator under both interfaces. OptionsFactory resolves
            // IEnumerable<IConfigureOptions<T>>; a named-only registration would never be
            // invoked. The IConfigureNamedOptions registration is what enables Get("scheme").
            BackOfficeSsoProviderOptionsConfigurator Factory(IServiceProvider sp)
            {
                var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
                return new BackOfficeSsoProviderOptionsConfigurator(
                    schemeName,
                    sp.GetRequiredService<IOptionsMonitor<SsoProviderOptions>>(),
                    sp.GetRequiredService<ILogger<BackOfficeSsoProviderOptionsConfigurator>>(),
                    onAutoLinkingFactory?.Invoke(loggerFactory),
                    onExternalLoginFactory?.Invoke(loggerFactory));
            }

            builder.Services.AddSingleton<IConfigureOptions<BackOfficeExternalLoginProviderOptions>>(Factory);
            builder.Services.AddSingleton<IConfigureNamedOptions<BackOfficeExternalLoginProviderOptions>>(Factory);

            builder.AddBackOfficeExternalLogins(logins =>
            {
                logins.AddBackOfficeLogin(authBuilder =>
                {
                    var scheme = authBuilder.SchemeForBackOffice(schemeName)
                        ?? throw new InvalidOperationException($"Failed to resolve back-office scheme for '{schemeName}'.");

                    var displayName = ResolveDisplayName(configuration, configSectionKey, fallback: schemeName);
                    var credentialsSection = configSectionKey + SsoConfigurationKeys.CredentialsSuffix;

                    configureScheme(authBuilder, scheme, displayName, configuration.GetSection(credentialsSection).Exists()
                        ? configuration
                        : configuration);
                });
            });

            return builder;
        }

        private static string ResolveDisplayName(IConfiguration configuration, string sectionKey, string fallback)
        {
            var value = configuration[sectionKey + ":DisplayName"];
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        private static void RegisterReservedCallbackPath(
            IServiceCollection services,
            IConfiguration configuration,
            string configSectionKey)
        {
            var callbackPath = configuration[configSectionKey + SsoConfigurationKeys.CredentialsSuffix + ":CallbackPath"];
            if (string.IsNullOrWhiteSpace(callbackPath))
            {
                return;
            }

            services.AddSingleton<IConfigureOptions<Umbraco.Cms.Core.Configuration.Models.GlobalSettings>>(
                new SsoCallbackReservedPathsConfigurator(callbackPath));
        }
    }
}
