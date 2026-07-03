using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Alumni.Data;
using Ph.Alumni.Services;

namespace Ph.Alumni.Auth;

/// <summary>
/// Production <see cref="IAlumniPasswordResetService"/>. Hosts the
/// forgot-password / reset-password / change-password flows. The
/// activation surface (<see cref="AlumniActivationService"/>) is left
/// untouched on purpose: building this as a sibling keeps the
/// well-tested activation paths free of new conditionals.
/// </summary>
public sealed class AlumniPasswordResetService : IAlumniPasswordResetService
{
    /// <summary>Minimum password length accepted on reset / change. Matches activation.</summary>
    public const int MinPasswordLength = AlumniActivationService.MinPasswordLength;

    private readonly IAlumniDataAccess dal;
    private readonly IAlumniPasswordResetTokenService tokens;
    private readonly IAlumniPasswordService passwords;
    private readonly IAlumniEmailSender email;
    private readonly IAlumniTokenRevoker revoker;
    private readonly IOptions<AlumniAuthSettings> settings;
    private readonly IClock clock;
    private readonly ILogger<AlumniPasswordResetService> logger;

    public AlumniPasswordResetService(
        IAlumniDataAccess dal,
        IAlumniPasswordResetTokenService tokens,
        IAlumniPasswordService passwords,
        IAlumniEmailSender email,
        IAlumniTokenRevoker revoker,
        IOptions<AlumniAuthSettings> settings,
        IClock clock,
        ILogger<AlumniPasswordResetService> logger)
    {
        this.dal = dal;
        this.tokens = tokens;
        this.passwords = passwords;
        this.email = email;
        this.revoker = revoker;
        this.settings = settings;
        this.clock = clock;
        this.logger = logger;
    }

    public async Task<AlumniPasswordResetRequestOutcome> RequestResetAsync(string email, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return new AlumniPasswordResetRequestOutcome(AlumniPasswordResetRequestResult.InvalidInput);
        }

        // Branch outcomes below all return the same Accepted shape so a
        // caller cannot enumerate email addresses by status code; the
        // log lines are server-side only.
        var normalisedEmail = email.Trim();
        var alumni = await dal.GetByEmailAsync(normalisedEmail, ct);

        if (alumni is null)
        {
            logger.LogInformation("[AlumniPasswordReset] Request ignored, {Email} not on file.", normalisedEmail);
            return new AlumniPasswordResetRequestOutcome(AlumniPasswordResetRequestResult.Accepted);
        }

        if (!IsResettable(alumni.StatusEnum))
        {
            logger.LogInformation(
                "[AlumniPasswordReset] Request ignored, {Email} is in non-resettable status {Status}.",
                normalisedEmail, alumni.StatusEnum);
            return new AlumniPasswordResetRequestOutcome(AlumniPasswordResetRequestResult.Accepted);
        }

        var cooldown = settings.Value.PasswordResetRequestCooldown;
        if (alumni.LastPasswordResetRequestedAt is { } lastRequested
            && cooldown > TimeSpan.Zero
            && clock.UtcNow - lastRequested < cooldown)
        {
            logger.LogInformation(
                "[AlumniPasswordReset] Request throttled, {Email} requested at {Last} within cooldown {Cooldown}.",
                normalisedEmail, lastRequested, cooldown);
            return new AlumniPasswordResetRequestOutcome(AlumniPasswordResetRequestResult.Accepted);
        }

        var token = tokens.Issue(alumni.Key, alumni.Email, alumni.PasswordHash ?? string.Empty);

        // Stamp the cooldown before sending so a retry storm stays
        // bounded even if SMTP is down. A failed send leaves the alumni
        // throttled until the cooldown elapses, then the next request
        // mints a fresh token.
        alumni.LastPasswordResetRequestedAt = clock.UtcNow;
        await dal.UpdateAsync(alumni, ct);

        try
        {
            await this.email.SendPasswordResetEmailAsync(alumni, token, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "[AlumniPasswordReset] Password-reset email failed for {Email}.", alumni.Email);
        }

        return new AlumniPasswordResetRequestOutcome(AlumniPasswordResetRequestResult.Accepted);
    }

    public async Task<AlumniPasswordResetValidation> ValidateAsync(string email, string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
        {
            return new AlumniPasswordResetValidation(AlumniPasswordResetResult.InvalidEmailOrToken, null);
        }

        var alumni = await dal.GetByEmailAsync(email.Trim(), ct);
        if (alumni is null)
        {
            return new AlumniPasswordResetValidation(AlumniPasswordResetResult.InvalidEmailOrToken, null);
        }

        if (!IsResettable(alumni.StatusEnum))
        {
            return new AlumniPasswordResetValidation(AlumniPasswordResetResult.AccountNotResettable, null);
        }

        try
        {
            var payload = tokens.Validate(token, email, alumni.PasswordHash ?? string.Empty);
            return new AlumniPasswordResetValidation(AlumniPasswordResetResult.Success, payload.ExpiresAtUtc);
        }
        catch (AlumniPasswordResetTokenException ex)
        {
            var result = ex.Reason == AlumniPasswordResetTokenFailure.Expired
                ? AlumniPasswordResetResult.TokenExpired
                : AlumniPasswordResetResult.InvalidEmailOrToken;
            return new AlumniPasswordResetValidation(result, null);
        }
    }

    public async Task<AlumniPasswordResetOutcome> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
        {
            return new AlumniPasswordResetOutcome(AlumniPasswordResetResult.InvalidEmailOrToken, null);
        }

        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < MinPasswordLength)
        {
            return new AlumniPasswordResetOutcome(AlumniPasswordResetResult.PasswordTooWeak, null);
        }

        var alumni = await dal.GetByEmailAsync(email.Trim(), ct);
        if (alumni is null)
        {
            return new AlumniPasswordResetOutcome(AlumniPasswordResetResult.InvalidEmailOrToken, null);
        }

        if (!IsResettable(alumni.StatusEnum))
        {
            return new AlumniPasswordResetOutcome(AlumniPasswordResetResult.AccountNotResettable, null);
        }

        try
        {
            tokens.Validate(token, email, alumni.PasswordHash ?? string.Empty);
        }
        catch (AlumniPasswordResetTokenException ex)
        {
            logger.LogInformation("[AlumniPasswordReset] Reset rejected for {Email}: {Reason}", alumni.Email, ex.Reason);
            var result = ex.Reason == AlumniPasswordResetTokenFailure.Expired
                ? AlumniPasswordResetResult.TokenExpired
                : AlumniPasswordResetResult.InvalidEmailOrToken;
            return new AlumniPasswordResetOutcome(result, null);
        }

        await ApplyPasswordChangeAsync(alumni, newPassword, ct);

        logger.LogInformation("[AlumniPasswordReset] Reset succeeded for {AlumniKey} ({Email}).", alumni.Key, alumni.Email);
        return new AlumniPasswordResetOutcome(AlumniPasswordResetResult.Success, alumni);
    }

    public async Task<AlumniPasswordChangeOutcome> ChangePasswordAsync(Guid alumniKey, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        if (alumniKey == Guid.Empty || string.IsNullOrEmpty(currentPassword))
        {
            return new AlumniPasswordChangeOutcome(AlumniPasswordChangeResult.InvalidCurrentPassword);
        }

        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < MinPasswordLength)
        {
            return new AlumniPasswordChangeOutcome(AlumniPasswordChangeResult.PasswordTooWeak);
        }

        var alumni = await dal.GetByKeyAsync(alumniKey, ct);
        if (alumni is null)
        {
            return new AlumniPasswordChangeOutcome(AlumniPasswordChangeResult.AlumniNotFound);
        }

        if (!IsResettable(alumni.StatusEnum))
        {
            // A LockedOut alumni cannot have made it this far (they are not
            // signed in), but Disabled / PendingActivation / PendingApproval
            // do not have a valid bearer either. Belt-and-suspenders, since
            // the endpoint is bearer-gated and the bearer is only minted for
            // Active accounts.
            return new AlumniPasswordChangeOutcome(AlumniPasswordChangeResult.AccountNotResettable);
        }

        if (!passwords.Verify(alumni, currentPassword))
        {
            logger.LogInformation("[AlumniPasswordChange] Wrong current password for {AlumniKey}.", alumni.Key);
            return new AlumniPasswordChangeOutcome(AlumniPasswordChangeResult.InvalidCurrentPassword);
        }

        await ApplyPasswordChangeAsync(alumni, newPassword, ct);

        logger.LogInformation("[AlumniPasswordChange] Password changed for {AlumniKey}.", alumni.Key);
        return new AlumniPasswordChangeOutcome(AlumniPasswordChangeResult.Success);
    }

    /// <summary>
    /// Shared "persist the new password and revoke outstanding tokens"
    /// step used by both reset and authenticated change-password. The
    /// revoke is best-effort and logged inside
    /// <see cref="IAlumniTokenRevoker"/>; this method does not roll back
    /// the password update on revoke failure.
    /// </summary>
    private async Task ApplyPasswordChangeAsync(AlumniRecord alumni, string newPassword, CancellationToken ct)
    {
        alumni.PasswordHash = passwords.Hash(alumni, newPassword);
        alumni.FailedAttempts = 0;
        if (alumni.StatusEnum == AlumniStatus.LockedOut)
        {
            alumni.StatusEnum = AlumniStatus.Active;
        }
        // Clear the cooldown so a future forgot-password attempt is not
        // mysteriously throttled by a stamp left over from before the reset.
        alumni.LastPasswordResetRequestedAt = null;

        await dal.UpdateAsync(alumni, ct);

        await revoker.RevokeAllForSubjectAsync(alumni.Key.ToString(), ct);
    }

    /// <summary>
    /// A reset / change is permitted only for Active and LockedOut alumni.
    /// PendingActivation has a different recovery path (admin re-approval
    /// or a fresh activation link); PendingApproval has not been admitted
    /// yet; Disabled has been blocked by an admin.
    /// </summary>
    private static bool IsResettable(AlumniStatus status)
        => status == AlumniStatus.Active || status == AlumniStatus.LockedOut;
}
