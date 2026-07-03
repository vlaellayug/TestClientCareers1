using System.Text.Json.Serialization;

namespace Ph.ContentApi.Contracts.Models
{
    /// <summary>
    /// Represents the short-lived personalized data used by the application completed page.
    /// </summary>
    public sealed record ApplicationCompletionDataResponse
    {
        [JsonPropertyName("applicationId")]
        public string ApplicationId { get; init; } = string.Empty;

        [JsonPropertyName("jobId")]
        public string JobId { get; init; } = string.Empty;

        [JsonPropertyName("jobReference")]
        public string JobReference { get; init; } = string.Empty;

        [JsonPropertyName("jobTitle")]
        public string JobTitle { get; init; } = string.Empty;

        [JsonPropertyName("firstName")]
        public string FirstName { get; init; } = string.Empty;

        [JsonPropertyName("lastName")]
        public string LastName { get; init; } = string.Empty;

        [JsonPropertyName("success")]
        public bool Success { get; init; }

        [JsonPropertyName("message")]
        public string? Message { get; init; }

        [JsonPropertyName("candidateId")]
        public string? CandidateId { get; init; }
    }
}
