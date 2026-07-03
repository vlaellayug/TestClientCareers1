using System.Text.Json.Serialization;

namespace Ph.EasyApply.Api.Models
{
    /// <summary>
    /// Represents the token payload returned by the generic application antiforgery endpoint.
    /// </summary>
    public sealed record AntiforgeryTokenResponse
    {
        /// <summary>
        /// Gets the request verification token the client should send back in the configured header.
        /// </summary>
        [JsonPropertyName("token")]
        public string? Token { get; init; }
    }
}
