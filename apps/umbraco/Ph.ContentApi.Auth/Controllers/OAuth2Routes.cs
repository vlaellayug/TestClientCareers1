namespace Ph.ContentApi.Auth.Controllers;

/// <summary>
/// Constants for OAuth 2.0 route paths.
/// </summary>
public static class OAuth2Routes
{
    /// <summary>
    /// Base path for all OAuth 2.0 endpoints.
    /// </summary>
    public const string BasePath = "/umbraco/hd/api/v1/oauth2";

    /// <summary>OAuth 2.0 authorization endpoint.</summary>
    public const string Authorize = $"{BasePath}/authorize";

    /// <summary>OAuth 2.0 token endpoint.</summary>
    public const string Token = $"{BasePath}/token";

    /// <summary>OAuth 2.0 token revocation endpoint.</summary>
    public const string Revoke = $"{BasePath}/revoke";

    /// <summary>OIDC userinfo endpoint (RFC: OpenID Connect Core 1.0 §5.3).</summary>
    public const string Userinfo = $"{BasePath}/userinfo";

    /// <summary>Login page endpoint.</summary>
    public const string Login = $"{BasePath}/login";

    /// <summary>External provider login initiation endpoint for the given provider key.</summary>
    public static string LoginProvider(string provider) => $"{BasePath}/login/{provider.ToLowerInvariant()}";

    /// <summary>External provider callback endpoint for the given provider key.</summary>
    public static string CallbackProvider(string provider) => $"{BasePath}/callback/{provider.ToLowerInvariant()}";
}
