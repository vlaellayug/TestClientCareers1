using System.Text.Json.Serialization;

namespace Ph.Ats.Icims.Models
{
    /// <summary>
    /// Response payload returned by the iCIMS OAuth token endpoint.
    /// </summary>
    public sealed class AccessTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("token_type")]
        public string TokenType { get; set; } = "Bearer";

        [JsonPropertyName("scope")]
        public string? Scope { get; set; }

        /// <summary>
        /// Number of seconds until the token expires.
        /// </summary>
        [JsonPropertyName("expires_in")]
        public int? ExpiresIn { get; set; }
    }
}
