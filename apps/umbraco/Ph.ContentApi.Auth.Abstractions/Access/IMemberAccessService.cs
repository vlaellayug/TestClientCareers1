using Microsoft.AspNetCore.Http;

namespace Ph.ContentApi.Auth.Abstractions.Access;

/// <summary>
/// Decision service for "is this caller allowed to access X" — used by HD API
/// authorization filters (e.g., <c>[AlumniAccess]</c>, <c>[AlumniNodeAccess]</c>).
/// </summary>
public interface IMemberAccessService
{
    /// <summary>True if the member is an approved, active user.</summary>
    Task<bool> CanAccessAsync(string memberId, CancellationToken ct = default);

    /// <summary>Pulls the authenticated member id from the current request (OpenIddict <c>sub</c> claim).</summary>
    Task<string?> GetCurrentMemberIdAsync(HttpContext httpContext);
}
