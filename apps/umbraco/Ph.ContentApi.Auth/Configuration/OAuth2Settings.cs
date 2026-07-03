namespace Ph.ContentApi.Auth.Configuration
{
    /// <summary>
    /// OAuth 2.0 authorization server settings for member authentication.
    /// Implements Authorization Code Flow + PKCE with refresh token support.
    /// </summary>
    public class OAuth2Settings
    {
        /// <summary>
        /// Enable OAuth 2.0 authorization server.
        /// When enabled, provides /oauth2/authorize, /oauth2/token, and /oauth2/revoke endpoints.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Allowed redirect URIs for OAuth 2.0 callbacks (security whitelist).
        /// Must be absolute URIs including scheme, host, port, and path.
        /// </summary>
        public string[] AllowedRedirectUris { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Access token lifetime in minutes (default: 60).
        /// Valid range: 1-1440 minutes (1 minute to 24 hours).
        /// </summary>
        public int AccessTokenLifetimeMinutes { get; set; } = 60;

        /// <summary>
        /// Refresh token lifetime in days (default: 14). Valid range: 1-90 days.
        /// </summary>
        public int RefreshTokenLifetimeDays { get; set; } = 14;

        /// <summary>
        /// Enable refresh token rotation (one-time use tokens). Recommended: true.
        /// </summary>
        public bool EnableTokenRotation { get; set; } = true;

        /// <summary>
        /// Authorization code lifetime in minutes (default: 10). Valid range: 1-10 minutes per OAuth 2.0 spec.
        /// </summary>
        public int AuthorizationCodeLifetimeMinutes { get; set; } = 10;
    }
}
