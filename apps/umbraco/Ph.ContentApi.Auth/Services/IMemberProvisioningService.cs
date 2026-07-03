using Umbraco.Cms.Core.Security;

namespace Ph.ContentApi.Auth.Services;

/// <summary>
/// Service for auto-provisioning Umbraco members from external identity providers.
/// </summary>
public interface IMemberProvisioningService
{
    /// <summary>
    /// Find or create a member from OIDC claims.
    /// If member exists with matching email, syncs group memberships.
    /// If member doesn't exist, creates a new one and assigns groups.
    /// </summary>
    Task<MemberIdentityUser> FindOrCreateMemberAsync(OidcValidationResult oidcResult, string provider);
}
