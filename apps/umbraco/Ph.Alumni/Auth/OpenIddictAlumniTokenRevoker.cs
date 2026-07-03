using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;

namespace Ph.Alumni.Auth;

/// <summary>
/// Production <see cref="IAlumniTokenRevoker"/>: walks every OpenIddict
/// token whose <c>sub</c> matches the supplied alumni key and calls
/// <see cref="IOpenIddictTokenManager.TryRevokeAsync"/> on each. After a
/// password change we want any outstanding access + refresh tokens to
/// stop working, otherwise a successful reset still leaves a recently
/// stolen bearer token usable for up to
/// <c>AlumniAuthSettings.AccessTokenLifetimeMinutes</c>, and a stolen
/// refresh token usable for up to
/// <c>AlumniAuthSettings.RefreshTokenLifetimeDays</c>.
/// </summary>
public sealed class OpenIddictAlumniTokenRevoker : IAlumniTokenRevoker
{
    private readonly IOpenIddictTokenManager tokenManager;
    private readonly ILogger<OpenIddictAlumniTokenRevoker> logger;

    public OpenIddictAlumniTokenRevoker(
        IOpenIddictTokenManager tokenManager,
        ILogger<OpenIddictAlumniTokenRevoker> logger)
    {
        this.tokenManager = tokenManager;
        this.logger = logger;
    }

    public async Task RevokeAllForSubjectAsync(string subject, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(subject)) return;

        var revoked = 0;
        var failed = 0;
        try
        {
            await foreach (var token in tokenManager.FindBySubjectAsync(subject, ct).WithCancellation(ct))
            {
                try
                {
                    if (await tokenManager.TryRevokeAsync(token, ct))
                    {
                        revoked++;
                    }
                    else
                    {
                        failed++;
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    logger.LogWarning(ex, "[AlumniAuth] TryRevokeAsync failed for one token of {Subject}; continuing.", subject);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Enumeration failure is logged but never propagated: a password
            // change should not be rolled back because the revoke pass
            // couldn't read the token store. The newly-issued PasswordHash
            // invalidates every still-outstanding reset token anyway, and
            // future logins will use the new credentials. Worst case here is
            // a short residual window of bearer-token validity that we'd
            // have closed sooner.
            logger.LogError(ex, "[AlumniAuth] Failed enumerating tokens for {Subject}; revoke pass aborted.", subject);
            return;
        }

        if (revoked > 0 || failed > 0)
        {
            logger.LogInformation(
                "[AlumniAuth] Revoked {Revoked} tokens for {Subject} ({Failed} failed).",
                revoked, subject, failed);
        }
    }
}
