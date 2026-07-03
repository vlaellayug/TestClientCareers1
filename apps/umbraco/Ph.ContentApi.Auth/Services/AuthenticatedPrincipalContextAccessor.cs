using Ph.ContentApi.Auth.Abstractions.Access;

namespace Ph.ContentApi.Auth.Services;

/// <summary>
/// Default per-request slot for the authenticated principal context.
/// Registered scoped so its lifetime tracks one OAuth request.
/// </summary>
public sealed class AuthenticatedPrincipalContextAccessor : IAuthenticatedPrincipalContextAccessor
{
    public AuthenticatedPrincipalContext? Current { get; set; }
}
