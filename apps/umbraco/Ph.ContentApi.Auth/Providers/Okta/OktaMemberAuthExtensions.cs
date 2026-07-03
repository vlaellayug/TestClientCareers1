using Microsoft.Extensions.Configuration;
using Ph.ContentApi.Auth.Internal;
using Umbraco.Cms.Core.Composing;

namespace Ph.ContentApi.Auth.Providers.Okta;

/// <summary>
/// Registers Okta as an external OIDC provider for member auth.
/// Reads <c>PhCreative:MemberAuth:Okta</c>.
/// </summary>
public static class OktaMemberAuthExtensions
{
    /// <summary>
    /// Authentication scheme name. Persisted in external-login records, so this
    /// is part of the deployed contract. Do not rename without a migration.
    /// </summary>
    public const string SchemeName = "Okta";

    /// <summary>Config section key under <c>PhCreative:MemberAuth</c>.</summary>
    public const string ConfigSectionKey = "Okta";

    public static IUmbracoBuilder AddOktaMemberAuth(this IUmbracoBuilder builder, IConfiguration configuration)
    {
        return MemberAuthProviderRegistrar.RegisterOidcProvider(
            builder,
            configuration,
            SchemeName,
            ConfigSectionKey);
    }
}
