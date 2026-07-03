using System.ComponentModel.DataAnnotations;

namespace Ph.Alumni.Auth;

/// <summary>
/// Settings for the alumni authentication pipeline. Bound from
/// <c>PhCreative:Alumni:Auth</c> in <c>appsettings.json</c>.
/// </summary>
public sealed class AlumniAuthSettings : IValidatableObject
{
    public const string ConfigSectionName = "Alumni:Auth";

    /// <summary>
    /// HMAC signing key for one-time activation tokens. Used only by the
    /// approval email flow: when an admin approves an access request, the
    /// server signs a "set your password" link with this key; when the alumni
    /// clicks the link, the same key verifies the signature hasn't been
    /// tampered with. Not used anywhere else in the auth pipeline (login,
    /// bearer-token issuance, and content gating all use separate secrets).
    /// Use a long random value (≥ 64 chars). Store in <c>appsettings.Local.json</c>
    /// or the encrypted DB config provider, never check it in.
    /// </summary>
    [Required]
    public string ActivationTokenSigningKey { get; set; } = string.Empty;

    /// <summary>Activation link lifetime. Defaults to 24h.</summary>
    public TimeSpan ActivationTokenLifetime { get; set; } = TimeSpan.FromHours(24);

    /// <summary>
    /// HMAC signing key for one-time password-reset tokens. Kept separate
    /// from <see cref="ActivationTokenSigningKey"/>: different purpose,
    /// different key, defence in depth. The reset token signature also
    /// folds in the alumni's current <c>PasswordHash</c>, so changing the
    /// password automatically invalidates outstanding reset links without
    /// a security-stamp column.
    /// Use a long random value (≥ 32 chars). Store in
    /// <c>appsettings.Local.json</c> or the encrypted DB config provider,
    /// never check it in.
    /// </summary>
    [Required]
    public string PasswordResetTokenSigningKey { get; set; } = string.Empty;

    /// <summary>Password-reset link lifetime. Defaults to 1h.</summary>
    public TimeSpan PasswordResetTokenLifetime { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Minimum gap between forgot-password requests for the same alumni
    /// row. Defaults to 60s. Prevents mailbomb / outbound-spam abuse of
    /// the anonymous forgot-password endpoint without needing global
    /// rate-limiter infrastructure. The 202 response shape is identical
    /// whether we sent the email or hit the cooldown.
    /// </summary>
    public TimeSpan PasswordResetRequestCooldown { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// After this many consecutive failed login attempts the alumni's status
    /// flips to <c>LockedOut</c>. Set to 0 to disable lockout.
    /// </summary>
    public int FailedAttemptLockoutThreshold { get; set; } = 10;

    /// <summary>Bearer access-token lifetime in minutes.</summary>
    [Range(1, 1440)]
    public int AccessTokenLifetimeMinutes { get; set; } = 60;

    /// <summary>Refresh-token lifetime in days.</summary>
    [Range(1, 90)]
    public int RefreshTokenLifetimeDays { get; set; } = 30;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ActivationTokenSigningKey.Length < 32)
        {
            yield return new ValidationResult(
                "ActivationTokenSigningKey must be at least 32 characters.",
                new[] { nameof(ActivationTokenSigningKey) });
        }

        if (ActivationTokenLifetime <= TimeSpan.Zero)
        {
            yield return new ValidationResult(
                "ActivationTokenLifetime must be positive.",
                new[] { nameof(ActivationTokenLifetime) });
        }

        if (PasswordResetTokenSigningKey.Length < 32)
        {
            yield return new ValidationResult(
                "PasswordResetTokenSigningKey must be at least 32 characters.",
                new[] { nameof(PasswordResetTokenSigningKey) });
        }

        if (PasswordResetTokenLifetime <= TimeSpan.Zero)
        {
            yield return new ValidationResult(
                "PasswordResetTokenLifetime must be positive.",
                new[] { nameof(PasswordResetTokenLifetime) });
        }

        if (PasswordResetRequestCooldown < TimeSpan.Zero)
        {
            yield return new ValidationResult(
                "PasswordResetRequestCooldown must be non-negative.",
                new[] { nameof(PasswordResetRequestCooldown) });
        }

        if (FailedAttemptLockoutThreshold < 0)
        {
            yield return new ValidationResult(
                "FailedAttemptLockoutThreshold must be non-negative.",
                new[] { nameof(FailedAttemptLockoutThreshold) });
        }
    }
}
