using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Ph.Alumni.Auth;

/// <summary>
/// Low-level HMAC-SHA256 sign/verify primitive shared by the alumni
/// activation and password-reset token services. The two services use
/// different signing keys, different version prefixes, and (for reset)
/// different "extra" inputs that bind the signature to mutable state
/// (the current password hash), but the on-the-wire payload format and
/// the constant-time signature check are the same.
///
/// Token shape:
/// <c>{version}.{guidN}.{base64UrlEmail}.{expiresTicks}.{base64UrlHmac}</c>
///
/// Versions in use:
/// <list type="bullet">
///   <item><c>v1</c>, activation token (see <see cref="AlumniActivationTokenService"/>)</item>
///   <item><c>r1</c>, password-reset token (see <see cref="AlumniPasswordResetTokenService"/>)</item>
/// </list>
/// Different versions are not interchangeable: a parser keyed to one
/// version will refuse a token signed with another. The signing key is
/// also separate per service, so version-confusion alone could not
/// produce a verifying signature even if the format matched.
/// </summary>
internal static class AlumniHmacTokenSigner
{
    /// <summary>
    /// Compose and sign a token. <paramref name="extraSignedInput"/> is
    /// folded into the HMAC input but not into the on-the-wire payload,
    /// so a verifier needs to know the same out-of-band state to
    /// reproduce the signature. For reset tokens this is the alumni's
    /// current <c>PasswordHash</c>, so changing the password invalidates
    /// every outstanding reset link without needing a separate
    /// security-stamp column.
    /// </summary>
    public static string Issue(
        string version,
        Guid alumniKey,
        string email,
        DateTime expiresAtUtc,
        string signingKey,
        string? extraSignedInput = null)
    {
        if (alumniKey == Guid.Empty) throw new ArgumentException("alumniKey is required.", nameof(alumniKey));
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("email is required.", nameof(email));

        var payload = $"{version}.{alumniKey:N}.{Base64UrlEncode(Encoding.UTF8.GetBytes(email))}.{expiresAtUtc.Ticks}";
        var signature = ComputeSignature(payload, signingKey, extraSignedInput);
        return $"{payload}.{signature}";
    }

    /// <summary>
    /// Parse and verify a token. Throws
    /// <see cref="AlumniSignedTokenException"/> with a typed reason on
    /// any failure (malformed, version mismatch, signature mismatch,
    /// expired, email mismatch). <paramref name="extraSignedInput"/>
    /// must match what was supplied at <see cref="Issue"/> time or the
    /// signature check will fail.
    /// </summary>
    public static AlumniSignedTokenPayload Validate(
        string token,
        string expectedVersion,
        string expectedEmail,
        string signingKey,
        DateTime utcNow,
        string? extraSignedInput = null)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new AlumniSignedTokenException(AlumniSignedTokenFailure.Malformed, "Token is empty.");
        }

        var parts = token.Split('.');
        if (parts.Length != 5 || parts[0] != expectedVersion)
        {
            throw new AlumniSignedTokenException(AlumniSignedTokenFailure.Malformed, "Token format is invalid.");
        }

        if (!Guid.TryParseExact(parts[1], "N", out var alumniKey))
        {
            throw new AlumniSignedTokenException(AlumniSignedTokenFailure.Malformed, "Token alumni key is invalid.");
        }

        string emailFromToken;
        try
        {
            emailFromToken = Encoding.UTF8.GetString(Base64UrlDecode(parts[2]));
        }
        catch (FormatException)
        {
            throw new AlumniSignedTokenException(AlumniSignedTokenFailure.Malformed, "Token email segment is invalid.");
        }

        if (!long.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var expiresAtTicks))
        {
            throw new AlumniSignedTokenException(AlumniSignedTokenFailure.Malformed, "Token expiry segment is invalid.");
        }

        var payload = string.Join('.', parts.Take(4));
        var expectedSig = ComputeSignature(payload, signingKey, extraSignedInput);
        if (!FixedTimeEquals(expectedSig, parts[4]))
        {
            throw new AlumniSignedTokenException(AlumniSignedTokenFailure.SignatureInvalid, "Token signature is invalid.");
        }

        var expiresAtUtc = new DateTime(expiresAtTicks, DateTimeKind.Utc);
        if (utcNow >= expiresAtUtc)
        {
            throw new AlumniSignedTokenException(AlumniSignedTokenFailure.Expired, "Token has expired.");
        }

        if (!string.Equals(emailFromToken, expectedEmail, StringComparison.OrdinalIgnoreCase))
        {
            throw new AlumniSignedTokenException(AlumniSignedTokenFailure.EmailMismatch, "Token does not match the supplied email.");
        }

        return new AlumniSignedTokenPayload(alumniKey, emailFromToken, expiresAtUtc);
    }

    private static string ComputeSignature(string payload, string key, string? extraSignedInput)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
        // The extra input, when present, is appended after a non-printable
        // delimiter so a colliding payload cannot be constructed by
        // shifting bytes between the payload and the extra-input segment.
        var input = extraSignedInput is null
            ? payload
            : payload + "\u001f" + extraSignedInput;
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Base64UrlEncode(hash);
    }

    private static string Base64UrlEncode(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }
        return Convert.FromBase64String(padded);
    }

    private static bool FixedTimeEquals(string a, string b)
    {
        var aBytes = Encoding.UTF8.GetBytes(a);
        var bBytes = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(aBytes, bBytes);
    }
}

/// <summary>Embedded token state returned by a successful validate.</summary>
public sealed record AlumniSignedTokenPayload(Guid AlumniKey, string Email, DateTime ExpiresAtUtc);

/// <summary>Typed failure reasons surfaced by <see cref="AlumniSignedTokenException"/>.</summary>
public enum AlumniSignedTokenFailure
{
    Malformed,
    SignatureInvalid,
    Expired,
    EmailMismatch,
}

public sealed class AlumniSignedTokenException : Exception
{
    public AlumniSignedTokenFailure Reason { get; }
    public AlumniSignedTokenException(AlumniSignedTokenFailure reason, string message)
        : base(message)
    {
        Reason = reason;
    }
}
