using Microsoft.Extensions.Logging;
using Ph.Alumni.Data;

namespace Ph.Alumni.Auth;

public sealed class AlumniActivationService : IAlumniActivationService
{
    /// <summary>Minimum password length accepted on activation.</summary>
    public const int MinPasswordLength = 8;

    private readonly IAlumniDataAccess dal;
    private readonly IAlumniActivationTokenService tokens;
    private readonly IAlumniPasswordService passwords;
    private readonly IClock clock;
    private readonly ILogger<AlumniActivationService> logger;

    public AlumniActivationService(
        IAlumniDataAccess dal,
        IAlumniActivationTokenService tokens,
        IAlumniPasswordService passwords,
        IClock clock,
        ILogger<AlumniActivationService> logger)
    {
        this.dal = dal;
        this.tokens = tokens;
        this.passwords = passwords;
        this.clock = clock;
        this.logger = logger;
    }

    public async Task<AlumniActivationOutcome> ActivateAsync(string email, string token, string newPassword, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
        {
            return new AlumniActivationOutcome(AlumniActivationResult.InvalidEmailOrToken, null);
        }

        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < MinPasswordLength)
        {
            return new AlumniActivationOutcome(AlumniActivationResult.PasswordTooWeak, null);
        }

        AlumniActivationTokenPayload payload;
        try
        {
            payload = tokens.Validate(token, email);
        }
        catch (AlumniActivationTokenException ex)
        {
            // Surface "expired" as its own status so the front-end can prompt for a fresh
            // request; everything else folds into the generic invalid-token outcome.
            var result = ex.Reason == AlumniActivationTokenFailure.Expired
                ? AlumniActivationResult.TokenExpired
                : AlumniActivationResult.InvalidEmailOrToken;
            logger.LogInformation("[AlumniAuth] Activation rejected for {Email}: {Reason}", email, ex.Reason);
            return new AlumniActivationOutcome(result, null);
        }

        var alumni = await dal.GetByKeyAsync(payload.AlumniKey, ct);
        if (alumni is null || !string.Equals(alumni.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            return new AlumniActivationOutcome(AlumniActivationResult.InvalidEmailOrToken, null);
        }

        if (alumni.StatusEnum == AlumniStatus.Disabled)
        {
            return new AlumniActivationOutcome(AlumniActivationResult.AccountDisabled, null);
        }

        if (alumni.StatusEnum == AlumniStatus.Active)
        {
            // Already activated — refuse to overwrite the password silently.
            return new AlumniActivationOutcome(AlumniActivationResult.AlreadyActivated, null);
        }

        alumni.PasswordHash = passwords.Hash(alumni, newPassword);
        alumni.StatusEnum = AlumniStatus.Active;
        alumni.FailedAttempts = 0;
        alumni.ApprovedAt ??= clock.UtcNow;
        alumni.Reason = null; // operational purpose ends — clear the access-request rationale.
        await dal.UpdateAsync(alumni, ct);

        logger.LogInformation("[AlumniAuth] Activated alumni {AlumniKey} ({Email})", alumni.Key, alumni.Email);
        return new AlumniActivationOutcome(AlumniActivationResult.Success, alumni);
    }

    public async Task<AlumniActivationValidation> ValidateAsync(string email, string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
        {
            return new AlumniActivationValidation(AlumniActivationResult.InvalidEmailOrToken, null);
        }

        AlumniActivationTokenPayload payload;
        try
        {
            payload = tokens.Validate(token, email);
        }
        catch (AlumniActivationTokenException ex)
        {
            var result = ex.Reason == AlumniActivationTokenFailure.Expired
                ? AlumniActivationResult.TokenExpired
                : AlumniActivationResult.InvalidEmailOrToken;
            return new AlumniActivationValidation(result, null);
        }

        var alumni = await dal.GetByKeyAsync(payload.AlumniKey, ct);
        if (alumni is null || !string.Equals(alumni.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            return new AlumniActivationValidation(AlumniActivationResult.InvalidEmailOrToken, null);
        }

        if (alumni.StatusEnum == AlumniStatus.Disabled)
        {
            return new AlumniActivationValidation(AlumniActivationResult.AccountDisabled, null);
        }

        if (alumni.StatusEnum == AlumniStatus.Active)
        {
            return new AlumniActivationValidation(AlumniActivationResult.AlreadyActivated, null);
        }

        return new AlumniActivationValidation(AlumniActivationResult.Success, payload.ExpiresAtUtc);
    }
}
