using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using Ph.BasePackage.Configuration;
using Ph.ContentApi.Contracts;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace Ph.Alumni.Auth;

/// <summary>
/// Seeds (or removes) the OpenIddict OAuth client used by the headless front-end to obtain
/// alumni bearer tokens via the password grant. Idempotent — re-runs on every boot to keep
/// the client descriptor in sync with current settings. When the Alumni feature is disabled,
/// any previously seeded client row is deleted so the password-grant surface cannot be reached.
/// </summary>
internal sealed class AlumniOAuthClientSeeder : INotificationAsyncHandler<UmbracoApplicationStartingNotification>
{
    private readonly IRuntimeState runtimeState;
    private readonly IServiceScopeFactory scopeFactory;
    private readonly IOptions<FeaturesConfig> features;
    private readonly ILogger<AlumniOAuthClientSeeder> logger;

    public AlumniOAuthClientSeeder(
        IRuntimeState runtimeState,
        IServiceScopeFactory scopeFactory,
        IOptions<FeaturesConfig> features,
        ILogger<AlumniOAuthClientSeeder> logger)
    {
        this.runtimeState = runtimeState;
        this.scopeFactory = scopeFactory;
        this.features = features;
        this.logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken)
    {
        if (runtimeState.Level != RuntimeLevel.Run) return;

        try
        {
            using var scope = scopeFactory.CreateScope();
            var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
            const string clientId = ApiConstants.OAuthClients.Alumni;
            var existing = await manager.FindByClientIdAsync(clientId, cancellationToken);

            if (!features.Value.Alumni)
            {
                if (existing is not null)
                {
                    await manager.DeleteAsync(existing, cancellationToken);
                    logger.LogInformation("[AlumniAuth] Removed OpenIddict client '{ClientId}' (Alumni feature disabled).", clientId);
                }
                return;
            }

            var descriptor = new OpenIddictApplicationDescriptor
            {
                ClientId = clientId,
                DisplayName = "Happydance Alumni headless client",
                Type = OpenIddictConstants.ClientTypes.Public,
                Permissions =
                {
                    OpenIddictConstants.Permissions.Endpoints.Token,
                    OpenIddictConstants.Permissions.Endpoints.Revocation,
                    OpenIddictConstants.Permissions.GrantTypes.Password,
                    OpenIddictConstants.Permissions.GrantTypes.RefreshToken,
                    // `openid` scope isn't in OpenIddictConstants.Permissions.Scopes
                    // (only Profile/Email/Phone/Address/Roles are). For openid the
                    // permission string is built via the scope prefix.
                    OpenIddictConstants.Permissions.Prefixes.Scope + OpenIddictConstants.Scopes.OpenId,
                },
            };

            if (existing is null)
            {
                await manager.CreateAsync(descriptor, cancellationToken);
                logger.LogInformation("[AlumniAuth] Seeded OpenIddict client '{ClientId}'.", clientId);
            }
            else
            {
                await manager.UpdateAsync(existing, descriptor, cancellationToken);
                logger.LogInformation("[AlumniAuth] Updated OpenIddict client '{ClientId}'.", clientId);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "[AlumniAuth] Failed to seed OpenIddict client.");
        }
    }
}
