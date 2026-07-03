using Ph.ContentApi.Auth.Abstractions.Models;

namespace Ph.ContentApi.Auth.Abstractions.Stores;

/// <summary>
/// Storage abstraction for authenticated member identities.
/// Implemented per backing store: <c>UmbracoMemberUserStore</c> for Umbraco Members,
/// <c>AlumniUserStore</c> for the custom <c>PhAlumni</c> table.
/// </summary>
public interface IMemberUserStore<TUser> where TUser : IMemberUser
{
    Task<TUser?> FindByIdAsync(string id, CancellationToken ct = default);

    Task<TUser?> FindByEmailAsync(string email, CancellationToken ct = default);

    Task<bool> ValidatePasswordAsync(TUser user, string password, CancellationToken ct = default);

    Task SetPasswordAsync(TUser user, string newPassword, CancellationToken ct = default);

    Task<TUser> CreateFromExternalIdpAsync(ExternalIdpResult result, CancellationToken ct = default);

    Task<IReadOnlyList<MemberClaim>> GetClaimsAsync(TUser user, CancellationToken ct = default);
}
