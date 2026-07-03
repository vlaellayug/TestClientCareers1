using System.ComponentModel.DataAnnotations;

namespace Ph.ContentApi.Auth.Configuration
{
    /// <summary>
    /// Configuration settings for member authentication in the HD Content API.
    /// Uses OAuth 2.0 Authorization Code Flow + PKCE for secure authentication.
    /// External OIDC providers are registered via per-provider extensions
    /// (e.g. <c>AddMicrosoftMemberAuth</c>, <c>AddOktaMemberAuth</c>) which bind
    /// their own <c>PhCreative:MemberAuth:{ProviderName}</c> sections.
    /// </summary>
    public class MemberAuthSettings : IValidatableObject
    {
        /// <summary>
        /// Section name within the PhCreative configuration block.
        /// Final JSON path: PhCreative:MemberAuth.
        /// </summary>
        public const string ConfigSectionName = "MemberAuth";

        /// <summary>
        /// Enable member authentication for protected content.
        /// When disabled, all content is accessible regardless of protection settings.
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Require authentication for protected content (can disable for testing).
        /// </summary>
        public bool RequireAuthForProtectedContent { get; set; } = true;

        /// <summary>
        /// OAuth 2.0 authorization server settings.
        /// </summary>
        public OAuth2Settings OAuth2 { get; set; } = new();

        /// <summary>
        /// Default member type for auto-provisioned members.
        /// Must have optional properties: externalProvider (textstring), externalSubject (textstring).
        /// </summary>
        public string DefaultMemberType { get; set; } = "Member";

        /// <summary>
        /// Default member group for auto-provisioned members.
        /// </summary>
        public string? DefaultMemberGroup { get; set; } = "Website Members";

        /// <summary>
        /// Validates settings at startup.
        /// </summary>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Enabled && OAuth2.Enabled)
            {
                if (OAuth2.AllowedRedirectUris.Length == 0)
                {
                    yield return new ValidationResult(
                        "OAuth2.AllowedRedirectUris must contain at least one URI when OAuth 2.0 is enabled. " +
                        "Add your frontend callback URLs (e.g., 'https://www.mysite.com/auth/callback', 'http://localhost:3000/auth/callback')",
                        new[] { "OAuth2.AllowedRedirectUris" });
                }

                foreach (var uri in OAuth2.AllowedRedirectUris)
                {
                    if (!Uri.TryCreate(uri, UriKind.Absolute, out _))
                    {
                        yield return new ValidationResult(
                            $"OAuth2.AllowedRedirectUris contains invalid URI: '{uri}'. Must be absolute URI with scheme (e.g., 'https://example.com/callback')",
                            new[] { "OAuth2.AllowedRedirectUris" });
                    }
                }

                if (OAuth2.AccessTokenLifetimeMinutes < 1 || OAuth2.AccessTokenLifetimeMinutes > 1440)
                {
                    yield return new ValidationResult(
                        "OAuth2.AccessTokenLifetimeMinutes must be between 1 and 1440 (24 hours)",
                        new[] { "OAuth2.AccessTokenLifetimeMinutes" });
                }

                if (OAuth2.RefreshTokenLifetimeDays < 1 || OAuth2.RefreshTokenLifetimeDays > 90)
                {
                    yield return new ValidationResult(
                        "OAuth2.RefreshTokenLifetimeDays must be between 1 and 90 days",
                        new[] { "OAuth2.RefreshTokenLifetimeDays" });
                }
            }
        }
    }
}
