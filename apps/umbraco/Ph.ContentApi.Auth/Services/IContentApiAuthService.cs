using Umbraco.Cms.Core.Security;

namespace Ph.ContentApi.Auth.Services;

/// <summary>
/// Service for resolving the current bearer-authenticated member.
/// </summary>
public interface IContentApiAuthService
{
    /// <summary>
    /// Get current authenticated member (from OAuth 2.0 token).
    /// </summary>
    Task<MemberIdentityUser?> GetCurrentMemberAsync();
}
