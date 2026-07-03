using System.Security.Claims;
using Ph.ContentApi.Auth.Abstractions.Access;
using Ph.ContentApi.Contracts;

namespace Ph.Alumni.Bridge;

/// <summary>
/// Alumni-aware binder that recognises both the native member client and the
/// alumni client. Replaces <c>DefaultOAuthClientPrincipalBinder</c> when the
/// alumni feature flag is on, so the authorize controller refuses to mint a
/// code when the cookie principal's kind does not match the requested client.
/// </summary>
public sealed class AlumniOAuthClientPrincipalBinder : IOAuthClientPrincipalBinder
{
    public bool IsClientAllowed(string clientId, string principalKind)
    {
        if (string.IsNullOrEmpty(clientId)) return false;
        return (clientId, principalKind) switch
        {
            (ApiConstants.OAuthClients.Member, PrincipalKinds.Member) => true,
            (ApiConstants.OAuthClients.Alumni, PrincipalKinds.Alumni) => true,
            _ => false,
        };
    }

    public string ResolveKind(ClaimsPrincipal principal)
    {
        return AlumniMemberPrincipal.IsAlumniIdentity(principal.Identity as ClaimsIdentity)
            ? PrincipalKinds.Alumni
            : PrincipalKinds.Member;
    }
}
