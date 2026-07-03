using Ph.ContentApi.Auth.Configuration;

namespace Ph.ContentApi.Auth.Internal;

/// <summary>
/// A single external OIDC provider registered with member auth.
/// </summary>
public sealed record MemberAuthProviderRegistration(
    string SchemeName,
    string DisplayName,
    OidcProviderSettings Settings);

/// <summary>
/// DI marker for a single provider registration. One instance is added per provider
/// by the provider extensions (e.g. <c>AddMicrosoftMemberAuth</c>); the registry
/// collects them via <see cref="IEnumerable{T}"/>.
/// </summary>
public interface IMemberAuthProviderRegistration
{
    MemberAuthProviderRegistration Value { get; }
}

internal sealed class MemberAuthProviderRegistrationHolder : IMemberAuthProviderRegistration
{
    public MemberAuthProviderRegistrationHolder(MemberAuthProviderRegistration value) => Value = value;
    public MemberAuthProviderRegistration Value { get; }
}

/// <summary>
/// Runtime lookup for all external OIDC providers registered with member auth.
/// Populated at composition time by the provider extensions.
/// </summary>
public interface IMemberAuthProviderRegistry
{
    /// <summary>All registered providers in registration order.</summary>
    IReadOnlyList<MemberAuthProviderRegistration> All { get; }

    /// <summary>
    /// Resolves a provider by name (case-insensitive). Returns the canonical
    /// scheme name + settings if found, or <c>false</c> if not registered.
    /// </summary>
    bool TryGet(string name, out MemberAuthProviderRegistration registration);
}

internal sealed class MemberAuthProviderRegistry : IMemberAuthProviderRegistry
{
    private readonly Dictionary<string, MemberAuthProviderRegistration> byName;

    public MemberAuthProviderRegistry(IEnumerable<IMemberAuthProviderRegistration> registrations)
    {
        byName = new Dictionary<string, MemberAuthProviderRegistration>(StringComparer.OrdinalIgnoreCase);
        var ordered = new List<MemberAuthProviderRegistration>();
        foreach (var r in registrations)
        {
            if (byName.ContainsKey(r.Value.SchemeName))
            {
                continue;
            }
            byName[r.Value.SchemeName] = r.Value;
            ordered.Add(r.Value);
        }
        All = ordered;
    }

    public IReadOnlyList<MemberAuthProviderRegistration> All { get; }

    public bool TryGet(string name, out MemberAuthProviderRegistration registration)
    {
        return byName.TryGetValue(name, out registration!);
    }
}
