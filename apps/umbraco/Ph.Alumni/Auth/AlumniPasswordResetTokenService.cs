using Microsoft.Extensions.Options;

namespace Ph.Alumni.Auth;

/// <summary>
/// Issues and validates one-time password-reset tokens. Built on the same
/// HMAC-SHA256 primitive as <see cref="AlumniActivationTokenService"/> but
/// with three differences that prevent token confusion across the two
/// flows:
/// <list type="bullet">
///   <item>Version prefix <c>r1</c> (vs <c>v1</c> for activation): a
///   parser keyed to one prefix refuses tokens for the other.</item>
///   <item>Separate signing key
///   (<see cref="AlumniAuthSettings.PasswordResetTokenSigningKey"/>):
///   defence in depth, so a leaked activation key cannot mint reset
///   tokens.</item>
///   <item>The alumni's current <c>PasswordHash</c> is folded into the
///   HMAC input. Once the password is changed, the hash changes, and
///   every outstanding reset signature stops verifying. Gives single-use
///   semantics without a new security-stamp column on
///   <c>hdAlumni</c>.</item>
/// </list>
/// Validate requires the caller to look up the current hash from the
/// DAL and pass it in: the token service is stateless and never touches
/// the database itself.
/// </summary>
public interface IAlumniPasswordResetTokenService
{
    /// <summary>
    /// Sign a reset token for the supplied alumni key + email, binding
    /// the signature to the alumni's current <paramref name="passwordHash"/>
    /// so a successful password change invalidates every outstanding
    /// token. <paramref name="passwordHash"/> may be empty when no hash
    /// is set (e.g. a freshly approved alumni that took the
    /// forgot-password path before clicking the activation link, see
    /// <see cref="AlumniPasswordResetService"/> for the policy on that).
    /// </summary>
    string Issue(Guid alumniKey, string email, string passwordHash);

    /// <summary>
    /// Validate a token against the alumni's current
    /// <paramref name="currentPasswordHash"/>. Returns the embedded
    /// alumni key + email on success; throws
    /// <see cref="AlumniPasswordResetTokenException"/> with a typed
    /// reason on any failure.
    /// </summary>
    AlumniPasswordResetTokenPayload Validate(string token, string expectedEmail, string currentPasswordHash);
}

public sealed record AlumniPasswordResetTokenPayload(Guid AlumniKey, string Email, DateTime ExpiresAtUtc);

public sealed class AlumniPasswordResetTokenException : Exception
{
    public AlumniPasswordResetTokenFailure Reason { get; }
    public AlumniPasswordResetTokenException(AlumniPasswordResetTokenFailure reason, string message)
        : base(message)
    {
        Reason = reason;
    }
}

public enum AlumniPasswordResetTokenFailure
{
    Malformed,
    SignatureInvalid,
    Expired,
    EmailMismatch,
}

public sealed class AlumniPasswordResetTokenService : IAlumniPasswordResetTokenService
{
    private const string Version = "r1";
    private readonly IOptions<AlumniAuthSettings> settings;
    private readonly IClock clock;

    public AlumniPasswordResetTokenService(IOptions<AlumniAuthSettings> settings, IClock clock)
    {
        this.settings = settings;
        this.clock = clock;
    }

    public string Issue(Guid alumniKey, string email, string passwordHash)
    {
        var s = settings.Value;
        var expiresAt = clock.UtcNow.Add(s.PasswordResetTokenLifetime);
        return AlumniHmacTokenSigner.Issue(
            Version,
            alumniKey,
            email,
            expiresAt,
            s.PasswordResetTokenSigningKey,
            extraSignedInput: passwordHash ?? string.Empty);
    }

    public AlumniPasswordResetTokenPayload Validate(string token, string expectedEmail, string currentPasswordHash)
    {
        var s = settings.Value;
        AlumniSignedTokenPayload payload;
        try
        {
            payload = AlumniHmacTokenSigner.Validate(
                token,
                Version,
                expectedEmail,
                s.PasswordResetTokenSigningKey,
                clock.UtcNow,
                extraSignedInput: currentPasswordHash ?? string.Empty);
        }
        catch (AlumniSignedTokenException ex)
        {
            throw new AlumniPasswordResetTokenException(MapFailure(ex.Reason), ex.Message);
        }

        return new AlumniPasswordResetTokenPayload(payload.AlumniKey, payload.Email, payload.ExpiresAtUtc);
    }

    private static AlumniPasswordResetTokenFailure MapFailure(AlumniSignedTokenFailure reason) => reason switch
    {
        AlumniSignedTokenFailure.Malformed => AlumniPasswordResetTokenFailure.Malformed,
        AlumniSignedTokenFailure.SignatureInvalid => AlumniPasswordResetTokenFailure.SignatureInvalid,
        AlumniSignedTokenFailure.Expired => AlumniPasswordResetTokenFailure.Expired,
        AlumniSignedTokenFailure.EmailMismatch => AlumniPasswordResetTokenFailure.EmailMismatch,
        _ => AlumniPasswordResetTokenFailure.Malformed,
    };
}
