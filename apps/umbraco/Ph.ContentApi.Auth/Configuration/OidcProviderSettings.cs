namespace Ph.ContentApi.Auth.Configuration
{
    /// <summary>
    /// OIDC provider settings for external identity providers (Azure AD, Okta).
    /// </summary>
    public class OidcProviderSettings
    {
        /// <summary>
        /// Enable this OIDC provider.
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Human-readable name shown on the login button (e.g. "Sign in with Google").
        /// When omitted, the provider key from <see cref="MemberAuthSettings.Providers"/> is used.
        /// </summary>
        public string? DisplayName { get; set; }

        /// <summary>
        /// OIDC Authority URL (e.g., https://login.microsoftonline.com/{tenant}/v2.0).
        /// </summary>
        public string? Authority { get; set; }

        /// <summary>
        /// Additional valid issuers (for Azure AD v1/v2 compatibility).
        /// </summary>
        public List<string>? AdditionalValidIssuers { get; set; }

        /// <summary>
        /// Client ID (Application ID) from the identity provider.
        /// </summary>
        public string? ClientId { get; set; }

        /// <summary>
        /// Client secret for confidential clients (required for redirect flow).
        /// </summary>
        public string? ClientSecret { get; set; }

        /// <summary>
        /// OIDC callback path for this provider.
        /// </summary>
        public string? CallbackPath { get; set; }

        /// <summary>
        /// Mapping of IdP groups to Umbraco member groups.
        /// </summary>
        public Dictionary<string, string> GroupMappings { get; set; } = new();
    }
}
