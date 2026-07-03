using Newtonsoft.Json;

namespace Ph.Ats.SmartRecruiters.Models.Json
{
    /// <summary>
    /// Represents the response when we use OAuth to request an access token
    /// </summary>
    public class AccessTokenResponse
    {
        [JsonProperty("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonProperty("token_type")]
        public string TokenType { get; set; } = string.Empty;

        /// <summary>
        /// This is the value in seconds
        /// </summary>
        [JsonProperty("expires_in")]
        public int ExpiresIn { get; set; }
    }
}
