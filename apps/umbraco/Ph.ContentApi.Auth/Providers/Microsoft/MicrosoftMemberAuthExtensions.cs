using Microsoft.Extensions.Configuration;
using Ph.ContentApi.Auth.Internal;
using Umbraco.Cms.Core.Composing;

namespace Ph.ContentApi.Auth.Providers.Microsoft;

/// <summary>
/// Registers Microsoft Entra ID as an external OIDC provider for member auth.
/// Reads <c>PhCreative:MemberAuth:Microsoft</c>.
/// </summary>
public static class MicrosoftMemberAuthExtensions
{
    /// <summary>
    /// Authentication scheme name. Persisted in external-login records, so this
    /// is part of the deployed contract. Do not rename without a migration.
    /// </summary>
    public const string SchemeName = "Microsoft";

    /// <summary>Config section key under <c>PhCreative:MemberAuth</c>.</summary>
    public const string ConfigSectionKey = "Microsoft";

    public static IUmbracoBuilder AddMicrosoftMemberAuth(this IUmbracoBuilder builder, IConfiguration configuration)
    {
        return MemberAuthProviderRegistrar.RegisterOidcProvider(
            builder,
            configuration,
            SchemeName,
            ConfigSectionKey,
            configureOptions: static (options, settings) =>
            {
                // Entra ID v1/v2 issuer compatibility: a v2.0 authority can still
                // emit tokens with the v1 issuer (sts.windows.net/...) when the
                // app registration was bumped from v1, so callers can supply
                // extra valid issuers to keep both shapes accepted.
                if (settings.AdditionalValidIssuers is { Count: > 0 } extra)
                {
                    options.TokenValidationParameters.ValidIssuers =
                        extra.Append(settings.Authority!).ToArray();
                }
            });
    }
}
