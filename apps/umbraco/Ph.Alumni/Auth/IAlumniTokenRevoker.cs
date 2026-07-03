namespace Ph.Alumni.Auth;

/// <summary>
/// Revokes outstanding OpenIddict access + refresh tokens for an alumni
/// subject. Abstracted behind an interface so the password-reset and
/// change-password services do not take a direct dependency on
/// OpenIddict's internal token-manager (and so the test suite can
/// substitute a recorder). The real implementation lives in
/// <c>OpenIddictAlumniTokenRevoker</c>.
/// </summary>
public interface IAlumniTokenRevoker
{
    /// <summary>
    /// Best-effort revoke every outstanding token whose <c>sub</c>
    /// claim matches <paramref name="subject"/>. Failures are swallowed
    /// (the password change must not roll back just because one of the
    /// revoke calls timed out) but they are logged by the
    /// implementation. <paramref name="subject"/> is the alumni's
    /// <c>Key</c> formatted as a standard GUID string (the same shape
    /// the principal carries in its <c>sub</c> claim).
    /// </summary>
    Task RevokeAllForSubjectAsync(string subject, CancellationToken ct = default);
}
