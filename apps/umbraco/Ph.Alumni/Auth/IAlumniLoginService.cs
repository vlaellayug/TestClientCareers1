using System.Security.Claims;
using Ph.Alumni.Data;

namespace Ph.Alumni.Auth;

public interface IAlumniLoginService
{
    /// <summary>
    /// Validates the supplied email + password against <c>hdAlumni</c>.
    /// On success, persists <c>LastLoginAt</c> and resets <c>FailedAttempts</c>;
    /// on failure, increments <c>FailedAttempts</c> and flips status to
    /// <see cref="AlumniStatus.LockedOut"/> once the configured threshold is reached.
    /// </summary>
    /// <returns>An outcome describing what happened. Error messages are
    /// intentionally indistinguishable across "no such alumni" and "wrong
    /// password" to prevent account enumeration.</returns>
    Task<AlumniLoginOutcome> AuthenticateAsync(string email, string password, CancellationToken ct = default);
}

public enum AlumniLoginResult
{
    /// <summary>Credentials valid and account is in a state that permits login.</summary>
    Success,

    /// <summary>Email unknown OR password wrong (deliberately not distinguished).</summary>
    InvalidCredentials,

    /// <summary>Account exists but is not in <see cref="AlumniStatus.Active"/>.</summary>
    AccountNotActive,

    /// <summary>Account is locked out (too many failed attempts) — try again later or reset.</summary>
    LockedOut,
}

/// <param name="Result">The outcome category.</param>
/// <param name="Alumni">The alumni record on <see cref="AlumniLoginResult.Success"/>; otherwise <c>null</c>.</param>
/// <param name="Status">The alumni's status when known (helps surface "not active" vs "locked out").</param>
public sealed record AlumniLoginOutcome(
    AlumniLoginResult Result,
    AlumniRecord? Alumni,
    AlumniStatus? Status);
