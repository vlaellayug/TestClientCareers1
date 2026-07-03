namespace Ph.ContentApi.Auth.Abstractions.Stores;

/// <summary>
/// Marker interface for a stored user record.
/// Concrete user types (e.g., MemberIdentityUser-backed, AlumniRecord-backed) implement this.
/// </summary>
public interface IMemberUser
{
    /// <summary>The id used as the OpenIddict <c>sub</c> claim.</summary>
    string Id { get; }

    string Email { get; }

    bool IsApproved { get; }
}
