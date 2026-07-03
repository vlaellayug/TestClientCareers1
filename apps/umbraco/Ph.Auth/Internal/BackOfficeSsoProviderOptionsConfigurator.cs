using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Auth.Configuration;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.BackOffice.Security;

namespace Ph.Auth.Internal
{
    /// <summary>
    /// Configures <see cref="BackOfficeExternalLoginProviderOptions"/> for a single SSO scheme
    /// by reading the matching <see cref="SsoProviderOptions"/> snapshot. One instance is
    /// registered per scheme via <see cref="IOptionsMonitor{TOptions}"/> so multiple providers
    /// can coexist without overwriting each other.
    /// </summary>
    internal sealed class BackOfficeSsoProviderOptionsConfigurator : IConfigureNamedOptions<BackOfficeExternalLoginProviderOptions>
    {
        private readonly string schemeName;
        private readonly IOptionsMonitor<SsoProviderOptions> providerOptions;
        private readonly ILogger<BackOfficeSsoProviderOptionsConfigurator> logger;
        private readonly Action<BackOfficeIdentityUser, ExternalLoginInfo>? onAutoLinkingOverride;
        private readonly Func<BackOfficeIdentityUser, ExternalLoginInfo, bool>? onExternalLoginOverride;

        public BackOfficeSsoProviderOptionsConfigurator(
            string schemeName,
            IOptionsMonitor<SsoProviderOptions> providerOptions,
            ILogger<BackOfficeSsoProviderOptionsConfigurator> logger,
            Action<BackOfficeIdentityUser, ExternalLoginInfo>? onAutoLinkingOverride = null,
            Func<BackOfficeIdentityUser, ExternalLoginInfo, bool>? onExternalLoginOverride = null)
        {
            this.schemeName = schemeName;
            this.providerOptions = providerOptions;
            this.logger = logger;
            this.onAutoLinkingOverride = onAutoLinkingOverride;
            this.onExternalLoginOverride = onExternalLoginOverride;
        }

        public void Configure(string? name, BackOfficeExternalLoginProviderOptions options)
        {
            if (name != "Umbraco." + schemeName)
            {
                return;
            }

            Configure(options);
        }

        public void Configure(BackOfficeExternalLoginProviderOptions options)
        {
            var settings = providerOptions.Get(schemeName);

            // Best-effort detection of "config section missing/misnamed": the named-options
            // pipeline always returns an instance, but if every value is at its default we
            // almost certainly didn't bind anything. Worth a warning at startup.
            if (settings.DefaultUserGroups.Length == 0
                && settings.AllowedEmailDomains.Length == 0
                && string.IsNullOrEmpty(settings.DisplayName))
            {
                logger.LogWarning(
                    "Back-office SSO scheme {Scheme} bound to an empty SsoProviderOptions — check the configuration section is present and spelled correctly.",
                    schemeName);
            }

            logger.LogInformation(
                "Configuring back-office SSO scheme {Scheme}: autoLink={AutoLink}, allowManualLinking={AllowManualLinking}, denyLocalLogin={DenyLocalLogin}, allowedDomains={AllowedDomains}, defaultUserGroups={DefaultUserGroups}, overrides=[autoLinking={HasAutoLinkingOverride}, externalLogin={HasExternalLoginOverride}]",
                schemeName,
                settings.AutoLinkExternalAccount,
                settings.AllowManualLinking,
                settings.DenyLocalLogin,
                settings.AllowedEmailDomains,
                settings.DefaultUserGroups,
                onAutoLinkingOverride is not null,
                onExternalLoginOverride is not null);

            options.ButtonColor = settings.ButtonColor;
            options.ButtonLook = settings.ButtonLook;
            options.Icon = settings.Icon;
            options.DenyLocalLogin = settings.DenyLocalLogin;

            options.AutoLinkOptions = new ExternalSignInAutoLinkOptions(
                autoLinkExternalAccount: settings.AutoLinkExternalAccount,
                defaultUserGroups: settings.DefaultUserGroups,
                defaultCulture: settings.DefaultCulture,
                allowManualLinking: settings.AllowManualLinking ?? false)
            {
                OnAutoLinking = onAutoLinkingOverride ?? CreateDefaultOnAutoLinking(schemeName, logger),
                OnExternalLogin = onExternalLoginOverride ?? CreateDefaultOnExternalLogin(schemeName, settings.AllowedEmailDomains, logger)
            };
        }

        private static Action<BackOfficeIdentityUser, ExternalLoginInfo> CreateDefaultOnAutoLinking(
            string scheme,
            ILogger logger)
        {
            return (user, loginInfo) =>
            {
                var claimTypes = loginInfo.Principal.Claims
                    .Select(claim => claim.Type)
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(type => type, StringComparer.Ordinal)
                    .Take(25)
                    .ToArray();

                logger.LogInformation(
                    "Back-office SSO auto-linking user for scheme {Scheme}. LoginProvider={LoginProvider}, externalIdentityAuthenticated={ExternalIdentityAuthenticated}, hasEmailClaim={HasEmailClaim}, claimCount={ClaimCount}, claimTypes={ClaimTypes}.",
                    scheme,
                    loginInfo.LoginProvider,
                    loginInfo.Principal.Identity?.IsAuthenticated,
                    loginInfo.Principal.Claims.Any(claim => IsEmailClaim(claim.Type)),
                    loginInfo.Principal.Claims.Count(),
                    claimTypes);

                if (loginInfo.Principal.Identity is { IsAuthenticated: true })
                {
                    user.IsApproved = true;
                }
            };
        }

        private static Func<BackOfficeIdentityUser, ExternalLoginInfo, bool> CreateDefaultOnExternalLogin(
            string scheme,
            string[] allowedDomains,
            ILogger logger)
        {
            return (user, _) =>
            {
                if (user is not { HasIdentity: true, IsApproved: true })
                {
                    logger.LogWarning(
                        "Back-office SSO sign-in denied for scheme {Scheme}: user has no identity or is not approved (hasIdentity={HasIdentity}, isApproved={IsApproved}).",
                        scheme,
                        user?.HasIdentity,
                        user?.IsApproved);
                    return false;
                }

                if (allowedDomains.Length == 0)
                {
                    logger.LogInformation(
                        "Back-office SSO sign-in allowed for {Email} on scheme {Scheme} (no domain restriction configured).",
                        user.Email,
                        scheme);
                    return true;
                }

                var email = user.Email;
                if (string.IsNullOrWhiteSpace(email))
                {
                    logger.LogWarning(
                        "Back-office SSO sign-in denied on scheme {Scheme}: external identity carried no email claim.",
                        scheme);
                    return false;
                }

                foreach (var domain in allowedDomains)
                {
                    if (email.EndsWith(domain, StringComparison.OrdinalIgnoreCase))
                    {
                        logger.LogInformation(
                            "Back-office SSO sign-in allowed for {Email} on scheme {Scheme} (matched domain {Domain}).",
                            email,
                            scheme,
                            domain);
                        return true;
                    }
                }

                logger.LogWarning(
                    "Back-office SSO sign-in denied for {Email} on scheme {Scheme}: email does not match any allowed domain ({AllowedDomains}).",
                    email,
                    scheme,
                    allowedDomains);
                return false;
            };
        }

        private static bool IsEmailClaim(string claimType)
        {
            return string.Equals(claimType, "email", StringComparison.OrdinalIgnoreCase)
                || string.Equals(claimType, System.Security.Claims.ClaimTypes.Email, StringComparison.OrdinalIgnoreCase);
        }
    }
}
