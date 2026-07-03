using System.Text.Json.Serialization;

namespace Ph.EasyApply.Api.Models
{
    /// <summary>
    /// Represents the response from a CRM system.
    /// </summary>
    public sealed class CrmResponse
    {
        /// <summary>
        /// Gets whether the CRM call succeeded.
        /// </summary>
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        /// <summary>
        /// Gets the CRM response message or failure detail.
        /// </summary>
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets the HTTP-style status code returned by the CRM integration.
        /// </summary>
        [JsonPropertyName("statusCode")]
        public int StatusCode { get; set; }

        /// <summary>
        /// Gets the CRM-side candidate identifier when the request succeeds.
        /// </summary>
        [JsonPropertyName("candidateId")]
        public string? CandidateId { get; set; }
    }
}
