using System.Text.Json.Serialization;

namespace Ph.EasyApply.Abstractions.Models
{
    /// <summary>
    /// Represents a request to look up applications, potentially filtering by job ID, a search term, or custom parameters.
    /// </summary>
    public sealed record ApplicationLookupRequest
    {
        /// <summary>
        /// Gets the unique identifier of the job associated with the applications to be looked up.
        /// This property is optional and can be null if the lookup is not job-specific.
        /// </summary>
        [JsonPropertyName("jobId")]
        public string? JobId { get; init; }

        /// <summary>
        /// Gets the general search term to filter applications.
        /// This property is optional and can be null if no general search is required.
        /// </summary>
        [JsonPropertyName("searchTerm")]
        public string? SearchTerm { get; init; }

        /// <summary>
        /// Gets a read-only dictionary of custom parameters that can be used for more specific filtering or criteria.
        /// The keys represent parameter names, and the values represent their corresponding string values.
        /// Defaults to an empty dictionary to ensure it's never null and can be safely iterated over.
        /// </summary>
        [JsonPropertyName("parameters")]
        public IReadOnlyDictionary<string, string?> Parameters { get; init; } = new Dictionary<string, string?>();
    }

    /// <summary>
    /// Represents the response structure for an application lookup operation.
    /// This record encapsulates the identifier of the data source and a list of available application options.
    /// </summary>
    public sealed record ApplicationLookupResponse
    {
        /// <summary>
        /// Gets the unique key identifying the source of the application data.
        /// This is used to correlate the lookup results with their origin.
        /// </summary>
        [JsonPropertyName("sourceKey")]
        public string SourceKey { get; init; } = string.Empty;

        /// <summary>
        /// Gets an immutable list of available application options.
        /// Each option represents a selectable item or configuration within the application context.
        /// </summary>
        [JsonPropertyName("options")]
        public IReadOnlyList<ApplicationOptionDto> Options { get; init; } = [];
    }

    /// <summary>
    /// Represents a request to run a configured server-side validation rule for a single field value.
    /// </summary>
    public sealed record ApplicationValidationRequest
    {
        [JsonPropertyName("jobId")]
        public string? JobId { get; init; }

        [JsonPropertyName("fieldId")]
        public string? FieldId { get; init; }

        [JsonPropertyName("value")]
        public string? Value { get; init; }

        [JsonPropertyName("parameters")]
        public IReadOnlyDictionary<string, string?> Parameters { get; init; } = new Dictionary<string, string?>();
    }

    /// <summary>
    /// Represents the result of a server-side validation call.
    /// </summary>
    public sealed record ApplicationValidationResponse
    {
        [JsonPropertyName("validatorKey")]
        public string ValidatorKey { get; init; } = string.Empty;

        [JsonPropertyName("isValid")]
        public bool IsValid { get; init; }

        [JsonPropertyName("message")]
        public string? Message { get; init; }

        [JsonPropertyName("errors")]
        public IReadOnlyDictionary<string, string[]> Errors { get; init; } = new Dictionary<string, string[]>();
    }

    /// <summary>
    /// Represents the duplicate-check status for a candidate and job pair.
    /// </summary>
    public sealed record ApplicationStatusResponse
    {
        [JsonPropertyName("candidateId")]
        public string CandidateId { get; init; } = string.Empty;

        [JsonPropertyName("jobId")]
        public string JobId { get; init; } = string.Empty;

        [JsonPropertyName("hasApplied")]
        public bool HasApplied { get; init; }

        [JsonPropertyName("existingCandidateId")]
        public string? ExistingCandidateId { get; init; }

        [JsonPropertyName("message")]
        public string? Message { get; init; }
    }

    /// <summary>
    /// Represents draft state metadata for a candidate application.
    /// </summary>
    public sealed record ApplicationDraftResponse
    {
        [JsonPropertyName("draftId")]
        public string DraftId { get; init; } = string.Empty;

        [JsonPropertyName("updatedUtc")]
        public DateTimeOffset UpdatedUtc { get; init; }

        [JsonPropertyName("hasDraft")]
        public bool HasDraft { get; init; }
    }
}
