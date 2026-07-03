using Microsoft.Extensions.Options;

namespace Ph.Alumni.Auth;

/// <summary>
/// Issues and validates one-time activation tokens for alumni who have just
/// been approved. The token is signed by HMAC-SHA256 with a secret from
/// <see cref="AlumniAuthSettings.ActivationTokenSigningKey"/> and carries
/// the alumni's key, email, and an expiry. No DB state: the signature
/// itself proves the token came from us, and the email link is "one-time"
/// in that consumption flips the alumni's <c>Status</c> to <c>Active</c>
/// and sets a <c>PasswordHash</c>; subsequent use of the same token has
/// nothing left to do.
/// Wire-format and signing primitive are shared with
/// <see cref="AlumniPasswordResetTokenService"/> via
/// <see cref="AlumniHmacTokenSigner"/>; the version prefix
/// (<c>v1</c> vs <c>r1</c>) and the signing key are different, so an
/// activation token can never be replayed as a reset token (and vice
/// versa).
/// </summary>
public interface IAlumniActivationTokenService
{
    /// <summary>
    /// Sign an activation token for the supplied alumni key + email.
    /// </summary>
    string Issue(Guid alumniKey, string email);

    /// <summary>
    /// Validate a token. Returns the embedded alumni key + email on success;
    /// throws <see cref="AlumniActivationTokenException"/> with a specific
    /// reason on failure (malformed, signature mismatch, expired, email mismatch).
    /// </summary>
    AlumniActivationTokenPayload Validate(string token, string expectedEmail);
}

public sealed record AlumniActivationTokenPayload(Guid AlumniKey, string Email, DateTime ExpiresAtUtc);

public sealed class AlumniActivationTokenException : Exception
{
    public AlumniActivationTokenFailure Reason { get; }
    public AlumniActivationTokenException(AlumniActivationTokenFailure reason, string message)
        : base(message)
    {
        Reason = reason;
    }
}

public enum AlumniActivationTokenFailure
{
    Malformed,
    SignatureInvalid,
    Expired,
    EmailMismatch,
}

public sealed class AlumniActivationTokenService : IAlumniActivationTokenService
{
    private const string Version = "v1";
    private readonly IOptions<AlumniAuthSettings> settings;
    private readonly IClock clock;

    public AlumniActivationTokenService(IOptions<AlumniAuthSettings> settings, IClock clock)
    {
        this.settings = settings;
        this.clock = clock;
    }

    public string Issue(Guid alumniKey, string email)
    {
        var s = settings.Value;
        var expiresAt = clock.UtcNow.Add(s.ActivationTokenLifetime);
        return AlumniHmacTokenSigner.Issue(
            Version,
            alumniKey,
            email,
            expiresAt,
            s.ActivationTokenSigningKey);
    }

    public AlumniActivationTokenPayload Validate(string token, string expectedEmail)
    {
        var s = settings.Value;
        AlumniSignedTokenPayload payload;
        try
        {
            payload = AlumniHmacTokenSigner.Validate(
                token,
                Version,
                expectedEmail,
                s.ActivationTokenSigningKey,
                clock.UtcNow);
        }
        catch (AlumniSignedTokenException ex)
        {
            throw new AlumniActivationTokenException(MapFailure(ex.Reason), ex.Message);
        }

        return new AlumniActivationTokenPayload(payload.AlumniKey, payload.Email, payload.ExpiresAtUtc);
    }

    private static AlumniActivationTokenFailure MapFailure(AlumniSignedTokenFailure reason) => reason switch
    {
        AlumniSignedTokenFailure.Malformed => AlumniActivationTokenFailure.Malformed,
        AlumniSignedTokenFailure.SignatureInvalid => AlumniActivationTokenFailure.SignatureInvalid,
        AlumniSignedTokenFailure.Expired => AlumniActivationTokenFailure.Expired,
        AlumniSignedTokenFailure.EmailMismatch => AlumniActivationTokenFailure.EmailMismatch,
        _ => AlumniActivationTokenFailure.Malformed,
    };
}
