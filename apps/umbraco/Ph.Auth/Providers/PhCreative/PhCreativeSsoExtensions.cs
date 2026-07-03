using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Identity.Web;
using Ph.Auth.Configuration;
using Ph.Auth.Internal;
using Umbraco.Cms.Core.Security;

namespace Ph.Auth.Providers.PhCreative
{
    public static class PhCreativeSsoExtensions
    {
        internal const string BackOfficeSchemeName = "MicrosoftUsersHD365";

        /// <summary>
        /// Logger category used by the PhCreative auth callbacks. The callbacks run outside DI,
        /// so we resolve a logger via <see cref="ILoggerFactory"/> and tag it with this name
        /// rather than a generic-bound type.
        /// </summary>
        private const string CallbackLoggerCategory = "Ph.Auth.Providers.PhCreative";

        /// <summary>
        /// Registers the internal Ph.Creative / Happydance Microsoft Entra ID SSO for the
        /// Umbraco back office. Reads <c>PhCreative:AzureSSO</c> (credentials may be supplied
        /// via <c>Ph.ConfigProviders</c>).
        /// </summary>
        public static IUmbracoBuilder AddPhCreativeBackOfficeSso(this IUmbracoBuilder builder, IConfiguration configuration)
        {
            builder.Services
                .AddOptions<PhCreativeAuthOptions>()
                .Bind(configuration.GetSection(PhCreativeAuthOptions.SectionKey));

            // Snapshot the bound options so the auth callbacks (which run outside any DI scope)
            // can access them without a service locator.
            var phOptionsSnapshot = new PhCreativeAuthOptions();
            configuration.GetSection(PhCreativeAuthOptions.SectionKey).Bind(phOptionsSnapshot);

            return SsoRegistrar.RegisterBackOfficeProvider(
                builder,
                configuration,
                BackOfficeSchemeName,
                SsoConfigurationKeys.PhCreativeAzureSso,
                static (authBuilder, scheme, displayName, config) =>
                {
                    var credentialsSection = SsoConfigurationKeys.PhCreativeAzureSso + SsoConfigurationKeys.CredentialsSuffix;

                    authBuilder.AddMicrosoftIdentityWebApp(
                            configureMicrosoftIdentityOptions: options =>
                            {
                                config.GetSection(credentialsSection).Bind(options);
                                options.SignInScheme = scheme;
                                options.Events = new OpenIdConnectEvents();
                                options.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
                            },
                            configureCookieAuthenticationOptions: options =>
                                config.GetSection(credentialsSection).Bind(options),
                            displayName: displayName,
                            openIdConnectScheme: scheme)
                        .EnableTokenAcquisitionToCallDownstreamApi(
                            options => config.GetSection(credentialsSection).Bind(options),
                            initialScopes: Array.Empty<string>())
                        .AddInMemoryTokenCaches();
                },
                onAutoLinkingFactory: loggerFactory =>
                {
                    var logger = loggerFactory.CreateLogger(CallbackLoggerCategory);
                    return (user, loginInfo) => ApplyClaimsToUser(user, loginInfo, phOptionsSnapshot, logger);
                },
                onExternalLoginFactory: loggerFactory =>
                {
                    var logger = loggerFactory.CreateLogger(CallbackLoggerCategory);
                    return (user, loginInfo) =>
                    {
                        if (user is not { HasIdentity: true, IsApproved: true })
                        {
                            logger.LogWarning(
                                "PhCreative SSO sign-in denied: user has no identity or is not approved (hasIdentity={HasIdentity}, isApproved={IsApproved}).",
                                user?.HasIdentity,
                                user?.IsApproved);
                            return false;
                        }

                        if (string.IsNullOrWhiteSpace(user.Email))
                        {
                            logger.LogWarning("PhCreative SSO sign-in denied: external identity carried no email claim.");
                            return false;
                        }

                        foreach (var domain in phOptionsSnapshot.SsoEmailDomains)
                        {
                            if (user.Email.EndsWith(domain, StringComparison.OrdinalIgnoreCase))
                            {
                                logger.LogInformation(
                                    "PhCreative SSO sign-in allowed for {Email} (matched domain {Domain}).",
                                    user.Email,
                                    domain);
                                ApplyClaimsToUser(user, loginInfo, phOptionsSnapshot, logger);
                                return true;
                            }
                        }

                        logger.LogWarning(
                            "PhCreative SSO sign-in denied for {Email}: email does not match any of the configured SsoEmailDomains ({Domains}).",
                            user.Email,
                            phOptionsSnapshot.SsoEmailDomains);
                        return false;
                    };
                });
        }

        private static void ApplyClaimsToUser(
            BackOfficeIdentityUser user,
            ExternalLoginInfo loginInfo,
            PhCreativeAuthOptions phOptions,
            ILogger logger)
        {
            user.Roles.Clear();

            var roleClaims = loginInfo.Principal.Claims.Where(c => c.Type == phOptions.RolesClaimType).ToArray();
            if (roleClaims.Length == 0)
            {
                logger.LogWarning(
                    "PhCreative auto-link for {Email}: no claims found for configured RolesClaimType {RolesClaimType}. User will be linked with no roles.",
                    user.Email,
                    phOptions.RolesClaimType);
            }

            foreach (var role in roleClaims)
            {
                user.AddRole(role.Value);
            }

            var displayClaim = loginInfo.Principal.Claims.FirstOrDefault(c => c.Type == phOptions.DisplayNameClaimType);
            if (displayClaim is null)
            {
                logger.LogDebug(
                    "PhCreative auto-link for {Email}: no claim of type {DisplayNameClaimType}; falling back to Identity.Name.",
                    user.Email,
                    phOptions.DisplayNameClaimType);
            }

            if (loginInfo.Principal.Identity?.Name is { } principalName)
            {
                user.Name = string.IsNullOrWhiteSpace(displayClaim?.Value) ? principalName : displayClaim!.Value;
                user.UserName = principalName;
            }

            user.IsApproved = true;

            logger.LogInformation(
                "PhCreative auto-link applied for {Email}: assigned {RoleCount} role(s), displayName={DisplayName}.",
                user.Email,
                roleClaims.Length,
                user.Name);
        }
    }
}
