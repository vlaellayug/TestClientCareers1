using System.Security.Claims;

namespace Ph.ContentApi.Auth.Abstractions.Access;

/// <summary>
/// Enforces the client-to-principal-kind binding for the OAuth 2.0 surface.
/// Each OAuth client (e.g. <c>umbraco-member</c>, <c>umbraco-alumni</c>) is
/// restricted to a single principal kind. Implementations of this contract are
/// the single source of truth for both the password-grant path (in the sign-in
/// manager) and the authorization-code path (in the authorize controller).
/// </summary>
public interface IOAuthClientPrincipalBinder
{
    /// <summary>
    /// Returns whether the supplied OAuth client is permitted to issue tokens
    /// for principals of the supplied kind. Unknown client ids must return
    /// false so adding a new client never accidentally widens the surface.
    /// </summary>
    bool IsClientAllowed(string clientId, string principalKind);

    /// <summary>
    /// Resolves the kind of the supplied (already authenticated) principal.
    /// Used by the authorize controller after <c>GetCurrentMemberAsync</c> to
    /// determine which client the principal is bound to.
    /// </summary>
    string ResolveKind(ClaimsPrincipal principal);
}

/// <summary>
/// String constants for the principal kinds recognised by the OAuth surface.
/// Strings (not an enum) so feature projects can contribute additional kinds
/// without forcing changes here.
/// </summary>
public static class PrincipalKinds
{
    /// <summary>A native Umbraco member.</summary>
    public const string Member = "member";

    /// <summary>An alumni projected through the alumni bridge.</summary>
    public const string Alumni = "alumni";
}
