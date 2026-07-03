using Microsoft.Extensions.Configuration;
using Ph.Auth.Configuration;
using Ph.Auth.Internal;
using Ph.Auth.JumpCloud;

namespace Ph.Auth.Providers.JumpCloud
{
    public static class JumpCloudSsoExtensions
    {
        internal const string BackOfficeSchemeName = "JumpCloudUsers";

        /// <summary>
        /// Registers JumpCloud SSO for the Umbraco back office. Reads <c>ClientSSO:JumpCloud</c>.
        /// </summary>
        public static IUmbracoBuilder AddJumpCloudBackOfficeSso(this IUmbracoBuilder builder, IConfiguration configuration)
        {
            return SsoRegistrar.RegisterBackOfficeProvider(
                builder,
                configuration,
                BackOfficeSchemeName,
                SsoConfigurationKeys.JumpCloud,
                static (authBuilder, scheme, displayName, config) =>
                {
                    authBuilder.AddJumpCloud(scheme, displayName, options =>
                        config.GetSection(SsoConfigurationKeys.JumpCloud + SsoConfigurationKeys.CredentialsSuffix).Bind(options));
                });
        }
    }
}
