using System.Text.Json.Serialization;

namespace Ph.Ats.Workday.Models.Json
{
    /// <summary>
    /// Represents the response when we use OAuth to request an access token
    /// </summary>
    /// <summary>
    /// Represents the structure of a JSON response received from an OAuth 2.0 token endpoint
    /// after a successful authorization grant. This model captures the essential tokens
    /// required for accessing protected resources and refreshing expired access tokens.
    /// </summary>
    public class AccessTokenResponse
    {
        /// <summary>
        /// Gets or sets the actual access token issued by the authorization server.
        /// This token is used to authenticate and authorize requests to protected resources.
        /// It is typically short-lived for security reasons.
        /// </summary>
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        /// <summary>
        /// Gets or sets the type of the access token issued.
        /// This value indicates how the access token should be used (e.g., "Bearer").
        /// </summary>
        [JsonPropertyName("token_type")]
        public string? TokenType { get; set; }

        /// <summary>
        /// Gets or sets the refresh token. This token is used to obtain a new access token
        /// when the current access token expires, without requiring the user to re-authenticate.
        /// This is crucial for maintaining long-lived sessions and improving user experience.
        /// </summary>
        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; set; }
    }
}
