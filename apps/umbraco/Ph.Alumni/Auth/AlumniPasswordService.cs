using Microsoft.AspNetCore.Identity;
using Ph.Alumni.Data;

namespace Ph.Alumni.Auth;

/// <summary>
/// Hashes and verifies alumni passwords using ASP.NET Core Identity's
/// <see cref="IPasswordHasher{TUser}"/> (PBKDF2 — same primitive Umbraco's
/// own member auth uses).
/// </summary>
public interface IAlumniPasswordService
{
    /// <summary>
    /// Hash a plaintext password for storage in <c>hdAlumni.PasswordHash</c>.
    /// </summary>
    string Hash(AlumniRecord alumni, string plaintext);

    /// <summary>
    /// Verify a plaintext password against the stored hash. Returns
    /// <c>true</c> if the password matches; <c>false</c> on mismatch or when
    /// the alumni has no stored hash (account not yet activated).
    /// </summary>
    bool Verify(AlumniRecord alumni, string plaintext);
}

public sealed class AlumniPasswordService : IAlumniPasswordService
{
    private readonly IPasswordHasher<AlumniRecord> hasher;

    public AlumniPasswordService(IPasswordHasher<AlumniRecord> hasher)
    {
        this.hasher = hasher;
    }

    public string Hash(AlumniRecord alumni, string plaintext)
    {
        if (alumni is null) throw new ArgumentNullException(nameof(alumni));
        if (string.IsNullOrEmpty(plaintext)) throw new ArgumentException("Password is required.", nameof(plaintext));
        return hasher.HashPassword(alumni, plaintext);
    }

    public bool Verify(AlumniRecord alumni, string plaintext)
    {
        if (alumni is null) throw new ArgumentNullException(nameof(alumni));
        if (string.IsNullOrEmpty(alumni.PasswordHash)) return false;
        if (string.IsNullOrEmpty(plaintext)) return false;

        var result = hasher.VerifyHashedPassword(alumni, alumni.PasswordHash, plaintext);
        return result == PasswordVerificationResult.Success
            || result == PasswordVerificationResult.SuccessRehashNeeded;
    }
}
