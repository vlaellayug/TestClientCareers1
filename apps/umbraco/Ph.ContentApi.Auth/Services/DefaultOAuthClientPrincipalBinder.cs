using System.Security.Claims;
using Ph.ContentApi.Auth.Abstractions.Access;
using Ph.ContentApi.Contracts;

namespace Ph.ContentApi.Auth.Services;

/// <summary>
/// Member-only binder. Bound to <see cref="ApiConstants.OAuthClients.Member"/>
/// for <see cref="PrincipalKinds.Member"/>. Any feature that introduces another
/// principal kind (e.g. alumni) replaces this registration with an extended
/// binder that recognises both clients.
/// </summary>
public sealed class DefaultOAuthClientPrincipalBinder : IOAuthClientPrincipalBinder
{
    public bool IsClientAllowed(string clientId, string principalKind)
    {
        if (string.IsNullOrEmpty(clientId)) return false;
        return clientId == ApiConstants.OAuthClients.Member
            && principalKind == PrincipalKinds.Member;
    }

    public string ResolveKind(ClaimsPrincipal principal) => PrincipalKinds.Member;
}
