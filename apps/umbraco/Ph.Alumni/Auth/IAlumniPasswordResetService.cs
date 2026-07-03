using Ph.Alumni.Data;

namespace Ph.Alumni.Auth;

/// <summary>
/// Drives the alumni forgot-password, reset-password (consume token),
/// and authenticated change-password flows. Built as siblings of
/// <see cref="IAlumniActivationService"/> rather than as a refactor of
/// it, so the well-tested activation surface stays untouched.
/// </summary>
public interface IAlumniPasswordResetService
{
    /// <summary>
    /// Handle a forgot-password request. Always succeeds from the
    /// caller's perspective: the outcome is intentionally
    /// indistinguishable across "email unknown", "alumni not in a
    /// resettable state", and "cooldown hit" so the response cannot be
    /// used to enumerate alumni email addresses. The service decides
    /// internally whether to send an email and update the cooldown
    /// stamp.
    /// </summary>
    Task<AlumniPasswordResetRequestOutcome> RequestResetAsync(string email, CancellationToken ct = default);

    /// <summary>
    /// Inspect a reset link without consuming it. Mirrors the activation
    /// validate path: lets the front-end render the right copy
    /// (form / expired / invalid) before the alumni types a password.
    /// </summary>
    Task<AlumniPasswordResetValidation> ValidateAsync(string email, string token, CancellationToken ct = default);

    /// <summary>
    /// Consume the reset token: hash the new password, store it, clear
    /// failed-attempt bookkeeping, flip <see cref="AlumniStatus.LockedOut"/>
    /// back to <see cref="AlumniStatus.Active"/>, and revoke any
    /// outstanding OpenIddict access + refresh tokens for this alumni.
    /// </summary>
    Task<AlumniPasswordResetOutcome> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken ct = default);

    /// <summary>
    /// Authenticated change-password. Verifies the supplied current
    /// password against the stored hash, then applies the new password
    /// using the same persist-and-revoke path as
    /// <see cref="ResetPasswordAsync"/>.
    /// </summary>
    Task<AlumniPasswordChangeOutcome> ChangePasswordAsync(Guid alumniKey, string currentPassword, string newPassword, CancellationToken ct = default);
}

public enum AlumniPasswordResetRequestResult
{
    /// <summary>
    /// The request was accepted. Email may or may not have been sent;
    /// the caller cannot tell and must not surface the difference.
    /// </summary>
    Accepted,

    /// <summary>Caller passed a blank or syntactically-invalid email. Surface as a 400.</summary>
    InvalidInput,
}

public enum AlumniPasswordResetResult
{
    Success,
    InvalidEmailOrToken,
    TokenExpired,
    AccountNotResettable,
    PasswordTooWeak,
}

public enum AlumniPasswordChangeResult
{
    Success,
    AlumniNotFound,
    InvalidCurrentPassword,
    AccountNotResettable,
    PasswordTooWeak,
}

public sealed record AlumniPasswordResetRequestOutcome(AlumniPasswordResetRequestResult Result);

public sealed record AlumniPasswordResetValidation(AlumniPasswordResetResult Result, DateTime? ExpiresAtUtc);

public sealed record AlumniPasswordResetOutcome(AlumniPasswordResetResult Result, AlumniRecord? Alumni);

public sealed record AlumniPasswordChangeOutcome(AlumniPasswordChangeResult Result);
