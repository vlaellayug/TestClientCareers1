namespace Ph.ContentApi.Auth.Abstractions.Models;

/// <summary>
/// Carries claims from an external IdP for auto-provisioning a member during sign-in.
/// </summary>
public sealed class ExternalIdpResult
{
    public string Provider { get; set; } = string.Empty;

    public string ProviderKey { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public IReadOnlyList<MemberClaim> AdditionalClaims { get; set; } = Array.Empty<MemberClaim>();
}
