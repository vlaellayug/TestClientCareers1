using System.Text.Json.Serialization;

namespace Ph.Ats.SuccessFactors.Models
{
    /// <summary>
    /// Represents the response when we use OAuth to request an access token
    /// </summary>
    public class AccessTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("token_type")]
        public required string TokenType { get; set; } = "Bearer";

        /// <summary>
        /// I believe this is number of seconds until the token expires
        /// </summary>
        [JsonPropertyName("expires_in")]
        public int? ExpiresIn { get; set; }
    }
}
