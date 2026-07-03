using Microsoft.AspNetCore.Authorization;

namespace Ph.Alumni.Auth;

/// <summary>
/// Requirement attached to the <c>AlumniOnly</c> policy. The role claim on a
/// bearer token only proves the principal once held alumni access; it does
/// not prove the underlying <c>hdAlumni</c> row is still active. This
/// requirement re-resolves the principal's <c>sub</c> against the DAL on
/// every request and rejects anything that is not an active alumni.
/// </summary>
public sealed class AlumniAccessRequirement : IAuthorizationRequirement
{
}
