using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Auth.Abstractions.Access;
using Ph.ContentApi.Auth.Configuration;
using Ph.ContentApi.Auth.Controllers;
using Ph.ContentApi.Auth.Internal;
using Ph.ContentApi.Auth.Services;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Security;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Ph.ContentApi.Auth.Composing;

/// <summary>
/// Registers OAuth 2.0 + OIDC member authentication services and OpenIddict server endpoints.
/// </summary>
public class MemberAuthComposer : IComposer
{
    /// <summary>
    /// Cookie scheme used to round-trip OIDC sign-in state for member-facing external providers.
    /// Kept separate from Identity.External so we don't collide with back-office or Umbraco-internal external login.
    /// </summary>
    public const string MemberExternalCookieScheme = "MemberOidcExternal";

    public void Compose(IUmbracoBuilder builder)
    {
        // Bind MemberAuthSettings to PhCreative:MemberAuth section.
        builder.Services.Configure<MemberAuthSettings>(
            builder.Config.GetPhSection(MemberAuthSettings.ConfigSectionName));
        builder.Services.AddOptions<MemberAuthSettings>().ValidateDataAnnotations().ValidateOnStart();

        // Read settings now (synchronously) so we can decide what to register.
        var settings = new MemberAuthSettings();
        builder.Config.GetPhSection(MemberAuthSettings.ConfigSectionName).Bind(settings);

        // Register auth services regardless of OAuth2 enabled state - some are used by content gating.
        builder.Services.AddScoped<IOidcTokenValidator, OidcTokenValidator>();
        builder.Services.AddScoped<IMemberProvisioningService, MemberProvisioningService>();
        builder.Services.AddScoped<IContentApiAuthService, ContentApiAuthService>();
        builder.Services.AddScoped<IContentApiMemberAccessService, ContentApiMemberAccessService>();

        // Default client-to-principal binder and per-request principal context.
        // Feature projects (e.g. Ph.Alumni) replace the binder via RemoveAll +
        // re-add so the alumni client and the alumni principal kind are also
        // recognised. TryAdd keeps the default unless something already swapped it.
        builder.Services.TryAddSingleton<IOAuthClientPrincipalBinder, DefaultOAuthClientPrincipalBinder>();
        builder.Services.TryAddScoped<IAuthenticatedPrincipalContextAccessor, AuthenticatedPrincipalContextAccessor>();

        // Aggregates per-provider registrations contributed by AddXxxMemberAuth extensions.
        // Safe to register unconditionally - it resolves an empty IEnumerable<> when no provider is wired.
        builder.Services.AddSingleton<IMemberAuthProviderRegistry, MemberAuthProviderRegistry>();

        if (settings.Enabled && settings.OAuth2.Enabled)
        {
            ConfigureOpenIddict(builder, settings);
            ConfigureExternalCookieScheme(builder.Services);

            builder.AddNotificationAsyncHandler<UmbracoApplicationStartingNotification, SeedOAuthClientHandler>();
        }
    }

    private static void ConfigureOpenIddict(IUmbracoBuilder builder, MemberAuthSettings settings)
    {
        // Umbraco already configures OpenIddict for backoffice authentication.
        // We extend the existing configuration to add member authentication endpoints.
        builder.Services.Configure<OpenIddictServerOptions>(options =>
        {
            options.AuthorizationEndpointUris.Add(new Uri(OAuth2Routes.Authorize, UriKind.Relative));
            options.TokenEndpointUris.Add(new Uri(OAuth2Routes.Token, UriKind.Relative));
            // Token + Userinfo enable passthrough below, which lets their MVC
            // controllers run after OpenIddict validates the protocol layer.
            // Revocation deliberately does NOT enable passthrough -- OpenIddict
            // handles the whole RFC 7009 flow internally (client_id check,
            // token lookup, revoke, response). Do not add a revocation
            // controller without also setting EnableRevocationEndpointPassthrough,
            // or it will silently never run.
            options.RevocationEndpointUris.Add(new Uri(OAuth2Routes.Revoke, UriKind.Relative));
            options.UserinfoEndpointUris.Add(new Uri(OAuth2Routes.Userinfo, UriKind.Relative));

            // Authorization code + refresh token grants with PKCE (S256).
            // Password grant is used by the alumni email/password login flow.
            options.GrantTypes.Add(GrantTypes.AuthorizationCode);
            options.GrantTypes.Add(GrantTypes.RefreshToken);
            options.GrantTypes.Add(GrantTypes.Password);
            options.ResponseTypes.Add(ResponseTypes.Code);
            options.CodeChallengeMethods.Add(CodeChallengeMethods.Sha256);
            options.Scopes.Add(Scopes.OpenId);
            options.Scopes.Add(Scopes.OfflineAccess);

            options.AccessTokenLifetime = TimeSpan.FromMinutes(settings.OAuth2.AccessTokenLifetimeMinutes);
            options.RefreshTokenLifetime = TimeSpan.FromDays(settings.OAuth2.RefreshTokenLifetimeDays);
            options.AuthorizationCodeLifetime = TimeSpan.FromMinutes(settings.OAuth2.AuthorizationCodeLifetimeMinutes);

            // Override OIDC discovery to advertise our member-auth endpoints
            // instead of Umbraco's default Delivery API security endpoints.
            // Both sets of routes are registered on the same OpenIddict server
            // (Umbraco's first), so the discovery handler picks Umbraco's URIs
            // unless we mutate the response after the fact. Issuer comes from
            // the incoming request, so dev / staging / prod get the right host
            // automatically without per-environment config.
            options.Handlers.Add(
                OpenIddictServerHandlerDescriptor.CreateBuilder<OpenIddictServerEvents.HandleConfigurationRequestContext>()
                    .UseInlineHandler(context =>
                    {
                        // Runs after OpenIddict's default attach-endpoints handlers have
                        // populated Issuer + the *Endpoint properties from the registered
                        // URI lists (which include Umbraco's defaults first, ours second).
                        // We overwrite with absolute URIs derived from the request's issuer
                        // so the base host / scheme tracks dev / staging / prod automatically.
                        var issuer = context.Issuer ?? context.Options.Issuer;
                        if (issuer is null) return default;

                        context.AuthorizationEndpoint = new Uri(issuer, OAuth2Routes.Authorize);
                        context.TokenEndpoint = new Uri(issuer, OAuth2Routes.Token);
                        context.RevocationEndpoint = new Uri(issuer, OAuth2Routes.Revoke);
                        context.UserinfoEndpoint = new Uri(issuer, OAuth2Routes.Userinfo);
                        return default;
                    })
                    .SetOrder(int.MaxValue)
                    .Build());
        });

        builder.Services.Configure<OpenIddictServerAspNetCoreOptions>(options =>
        {
            options.EnableTokenEndpointPassthrough = true;
            options.EnableUserinfoEndpointPassthrough = true;
        });
    }

    /// <summary>
    /// Registers the temporary cookie scheme that holds the external OIDC principal
    /// between the IdP callback and our controller action. Individual OIDC handlers
    /// are registered by per-provider extensions (<c>AddMicrosoftMemberAuth</c>,
    /// <c>AddOktaMemberAuth</c>, ...) called from <c>Program.cs</c>.
    /// </summary>
    private static void ConfigureExternalCookieScheme(IServiceCollection services)
    {
        services.AddAuthentication().AddCookie(MemberExternalCookieScheme, options =>
        {
            options.Cookie.Name = "Member.Oidc.External";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(15);
            options.SlidingExpiration = false;
        });
    }
}

/// <summary>
/// Seeds the "umbraco-member" OAuth 2.0 client on application startup.
/// This follows the same pattern Umbraco uses for its Delivery API member client.
/// </summary>
internal sealed class SeedOAuthClientHandler : INotificationAsyncHandler<UmbracoApplicationStartingNotification>
{
    private readonly IRuntimeState _runtimeState;
    private readonly ILogger<SeedOAuthClientHandler> _logger;
    private readonly MemberAuthSettings _settings;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public SeedOAuthClientHandler(
        IRuntimeState runtimeState,
        IOptions<MemberAuthSettings> settings,
        ILogger<SeedOAuthClientHandler> logger,
        IServiceScopeFactory serviceScopeFactory)
    {
        _runtimeState = runtimeState;
        _logger = logger;
        _serviceScopeFactory = serviceScopeFactory;
        _settings = settings.Value;
    }

    public async Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("SeedOAuthClientHandler starting - RuntimeLevel: {Level}", _runtimeState.Level);

            if (_runtimeState.Level != RuntimeLevel.Run)
            {
                _logger.LogWarning("Runtime level is not Run, skipping OAuth client seeding");
                return;
            }

            _logger.LogInformation("MemberAuth settings - Enabled: {Enabled}, OAuth2.Enabled: {OAuth2Enabled}",
                _settings.Enabled, _settings.OAuth2?.Enabled ?? false);

            if (!_settings.Enabled || !(_settings.OAuth2?.Enabled ?? false))
            {
                _logger.LogWarning("OAuth2 member authentication is not enabled");
                return;
            }

            using IServiceScope scope = _serviceScopeFactory.CreateScope();
            IMemberApplicationManager memberApplicationManager = scope.ServiceProvider.GetRequiredService<IMemberApplicationManager>();

            if (!ValidateRedirectUrls(_settings.OAuth2.AllowedRedirectUris))
            {
                return;
            }

            var redirectUris = _settings.OAuth2.AllowedRedirectUris
                .Select(uri => new Uri(uri))
                .ToArray();

            _logger.LogInformation("Calling EnsureMemberApplicationAsync with {Count} redirect URIs: {Uris}",
                redirectUris.Length, string.Join(", ", redirectUris.Select(u => u.ToString())));

            await memberApplicationManager.EnsureMemberApplicationAsync(
                loginRedirectUrls: redirectUris,
                logoutRedirectUrls: Array.Empty<Uri>(),
                cancellationToken);

            _logger.LogInformation("OAuth 2.0 client 'umbraco-member' configured successfully with {Count} redirect URIs", redirectUris.Length);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to seed OAuth client: {Message}", ex.Message);
            throw;
        }
    }

    private bool ValidateRedirectUrls(string[] redirectUrls)
    {
        if (redirectUrls.Length == 0)
        {
            _logger.LogWarning("No redirect URLs defined for OAuth 2.0 member authentication - cannot enable OAuth 2.0");
            return false;
        }

        foreach (var url in redirectUrls)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out _))
            {
                _logger.LogWarning("Invalid redirect URL '{Url}' - all URLs must be absolute", url);
                return false;
            }
        }

        return true;
    }
}
