using System.Text.Json.Serialization;

namespace Ph.Ats.WorkdayDirect.Soap.Models
{
    /// <summary>
    /// Represents the response from the Workday API when requesting an access token.
    /// </summary>
    public class WorkdayTokenResponse
    {
        /// <summary>
        /// Gets the access token that is then used t authenticate requests to the Workday API via the bearer token scheme.
        /// </summary>
        [JsonPropertyName("access_token")]
        public required string AccessToken { get; init; }

        /// <summary>
        /// Gets the type of token that is returned. This is typically "Bearer".
        /// </summary>
        [JsonPropertyName("token_type")]
        public required string TokenType { get; init; }

        /// <summary>
        /// Gets the refresh token that is used to obtain a new access token when the current one expires.
        /// </summary>
        /// <remarks>
        /// In this instance, the refresh token is fixed and does not change and is the one we set.
        /// </remarks>
        [JsonPropertyName("refresh_token")]
        public required string RefreshToken { get; init; }

        /// <summary>
        /// A proper OAth2 token response would include an expires_in field that indicates the number of seconds until the token expires. But Workday does not include this field in the response.
        /// </summary>
        /// <remarks>
        /// This is a placeholder for the expires_in field that is typically included in OAuth2 token responses. Workday does not include this field in the response, so it is set to null.
        /// </remarks>
        [JsonPropertyName("expires_in")]
        public int? ExpiresIn { get; init; }

        public override string ToString() => $"AccessToken: {AccessToken}, TokenType: {TokenType}, RefreshToken: {RefreshToken}";
    }
}
