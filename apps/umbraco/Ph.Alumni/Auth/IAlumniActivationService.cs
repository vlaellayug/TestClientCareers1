using Ph.Alumni.Data;

namespace Ph.Alumni.Auth;

public interface IAlumniActivationService
{
    /// <summary>
    /// Validates the activation token, sets the alumni's password hash, flips
    /// <c>Status</c> to <see cref="AlumniStatus.Active"/>, and persists. Idempotent
    /// failure mode: if the alumni is already <c>Active</c>, the call is rejected
    /// with <see cref="AlumniActivationResult.AlreadyActivated"/> rather than
    /// silently overwriting the password.
    /// </summary>
    Task<AlumniActivationOutcome> ActivateAsync(string email, string token, string newPassword, CancellationToken ct = default);

    /// <summary>
    /// Inspect an activation link without consuming it. Used by the front-end
    /// activation page to decide whether to show the password form, the
    /// "expired link" copy, or the "already activated" copy before the user
    /// types a password. Never mutates state.
    /// </summary>
    Task<AlumniActivationValidation> ValidateAsync(string email, string token, CancellationToken ct = default);
}

public enum AlumniActivationResult
{
    Success,
    InvalidEmailOrToken,
    TokenExpired,
    AlreadyActivated,
    AccountDisabled,
    PasswordTooWeak,
}

public sealed record AlumniActivationOutcome(AlumniActivationResult Result, AlumniRecord? Alumni);

/// <summary>
/// Read-only check result. <see cref="Result"/> is reused from the activate
/// path so the front-end can switch on the same set of reasons. <see cref="ExpiresAtUtc"/>
/// is only populated on <see cref="AlumniActivationResult.Success"/>.
/// </summary>
public sealed record AlumniActivationValidation(AlumniActivationResult Result, DateTime? ExpiresAtUtc);
