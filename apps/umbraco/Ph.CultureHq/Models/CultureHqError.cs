using System.Text.Json.Serialization;

namespace Ph.CultureHq.Models
{
    /// <summary>
    /// The wire error body returned by the CultureHQ API. The <see cref="Error"/> code is
    /// one of <c>invalid_query</c>, <c>invalid_organization</c>, <c>missing_token</c>,
    /// <c>invalid_token</c>, <c>inactive_token</c>, <c>inactive_partner</c>,
    /// <c>rate_limited</c>, or <c>partner_approved_stories_failed</c>.
    /// </summary>
    public sealed class CultureHqError
    {
        [JsonPropertyName("error")]
        public string? Error { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }
}
