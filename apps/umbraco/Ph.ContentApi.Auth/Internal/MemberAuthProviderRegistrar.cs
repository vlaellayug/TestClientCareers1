using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Auth.Composing;
using Ph.ContentApi.Auth.Configuration;
using Umbraco.Cms.Core.Composing;

namespace Ph.ContentApi.Auth.Internal;

/// <summary>
/// Shared scaffold used by per-provider extensions (e.g. <c>AddMicrosoftMemberAuth</c>,
/// <c>AddOktaMemberAuth</c>) to register a standards-compliant OIDC handler with
/// member auth. Mirrors the role of <c>SsoRegistrar</c> in <c>Ph.Auth</c>.
/// </summary>
public static class MemberAuthProviderRegistrar
{
    /// <summary>
    /// Registers a standards-compliant OIDC provider with member auth. No-op if
    /// member auth is disabled at the top level, or if the provider's own
    /// settings are missing/disabled.
    /// </summary>
    /// <param name="builder">Umbraco builder.</param>
    /// <param name="configuration">Configuration root.</param>
    /// <param name="schemeName">
    /// Canonical scheme name. Also used as the dictionary key in the registry and
    /// (lower-cased) the route token for <c>/oauth2/login/{provider}</c>.
    /// </param>
    /// <param name="configSectionKey">
    /// Key under <c>PhCreative:MemberAuth</c> to bind <see cref="OidcProviderSettings"/> from.
    /// </param>
    /// <param name="configureOptions">
    /// Optional provider-specific tweak applied after the shared defaults
    /// (e.g. Microsoft's <c>AdditionalValidIssuers</c>).
    /// </param>
    public static IUmbracoBuilder RegisterOidcProvider(
        IUmbracoBuilder builder,
        IConfiguration configuration,
        string schemeName,
        string configSectionKey,
        Action<OpenIdConnectOptions, OidcProviderSettings>? configureOptions = null)
    {
        var memberAuth = new MemberAuthSettings();
        configuration.GetPhSection(MemberAuthSettings.ConfigSectionName).Bind(memberAuth);
        if (!memberAuth.Enabled || !memberAuth.OAuth2.Enabled)
        {
            return builder;
        }

        var providerSection = configuration.GetPhSection($"{MemberAuthSettings.ConfigSectionName}:{configSectionKey}");
        var settings = providerSection.Get<OidcProviderSettings>() ?? new OidcProviderSettings();

        if (!settings.Enabled || string.IsNullOrEmpty(settings.Authority) || string.IsNullOrEmpty(settings.ClientId))
        {
            return builder;
        }

        var registration = new MemberAuthProviderRegistration(
            SchemeName: schemeName,
            DisplayName: settings.DisplayName ?? $"Sign in with {schemeName}",
            Settings: settings);

        builder.Services.AddSingleton<IMemberAuthProviderRegistration>(
            new MemberAuthProviderRegistrationHolder(registration));

        builder.Services.AddAuthentication()
            .AddOpenIdConnect(schemeName, options =>
            {
                options.SignInScheme = MemberAuthComposer.MemberExternalCookieScheme;
                options.Authority = settings.Authority;
                options.ClientId = settings.ClientId;
                options.ClientSecret = settings.ClientSecret;
                options.ResponseType = "code";
                options.UsePkce = true;
                options.SaveTokens = true;
                options.GetClaimsFromUserInfoEndpoint = true;
                options.CallbackPath = !string.IsNullOrEmpty(settings.CallbackPath)
                    ? settings.CallbackPath
                    : $"/umbraco/hd/auth/signin-{schemeName.ToLowerInvariant()}-member";

                options.Scope.Clear();
                options.Scope.Add("openid");
                options.Scope.Add("profile");
                options.Scope.Add("email");

                options.TokenValidationParameters.NameClaimType = "name";

                configureOptions?.Invoke(options, settings);
            });

        return builder;
    }
}
