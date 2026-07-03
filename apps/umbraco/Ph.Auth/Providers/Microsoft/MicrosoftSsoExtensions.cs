using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ph.Auth.Configuration;
using Ph.Auth.Internal;

namespace Ph.Auth.Providers.Microsoft
{
    public static class MicrosoftSsoExtensions
    {
        internal const string BackOfficeSchemeName = "MicrosoftUsers";

        /// <summary>
        /// Registers Microsoft Account OAuth SSO for the Umbraco back office.
        /// Reads <c>ClientSSO:Microsoft</c>.
        /// </summary>
        public static IUmbracoBuilder AddMicrosoftBackOfficeSso(this IUmbracoBuilder builder, IConfiguration configuration)
        {
            return SsoRegistrar.RegisterBackOfficeProvider(
                builder,
                configuration,
                BackOfficeSchemeName,
                SsoConfigurationKeys.Microsoft,
                static (authBuilder, scheme, displayName, config) =>
                {
                    authBuilder.AddMicrosoftAccount(scheme, displayName, options =>
                        config.GetSection(SsoConfigurationKeys.Microsoft + SsoConfigurationKeys.CredentialsSuffix).Bind(options));
                });
        }
    }
}
