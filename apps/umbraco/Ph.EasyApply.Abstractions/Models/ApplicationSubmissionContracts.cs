using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;

namespace Ph.EasyApply.Abstractions.Models
{
    /// <summary>
    /// Represents the generic application submission request payload.
    /// </summary>
    public sealed record ApplicationSubmitRequest
    {
        [JsonPropertyName("formId")]
        [Required(ErrorMessage = "A formId is required.")]
        public string FormId { get; init; } = string.Empty;

        [JsonPropertyName("jobId")]
        [Required(ErrorMessage = "A jobId is required.")]
        public string JobId { get; init; } = string.Empty;

        [JsonPropertyName("jobReference")]
        public string? JobReference { get; init; }

        [JsonPropertyName("candidateId")]
        public string? CandidateId { get; init; }

        [JsonPropertyName("submissionId")]
        public string? SubmissionId { get; init; }

        [JsonPropertyName("values")]
        public IReadOnlyList<ApplicationSubmissionValueDto> Values { get; init; } = [];

        [JsonPropertyName("files")]
        public IReadOnlyList<ApplicationSubmissionFileDto> Files { get; init; } = [];

        [JsonPropertyName("meta")]
        public IReadOnlyDictionary<string, string?> Meta { get; init; } = new Dictionary<string, string?>();
    }

    /// <summary>
    /// Represents a submitted value field within the generic application payload.
    /// </summary>
    public sealed record ApplicationSubmissionValueDto
    {
        [JsonPropertyName("fieldId")]
        [Required(ErrorMessage = "A fieldId is required.")]
        public string FieldId { get; init; } = string.Empty;

        [JsonPropertyName("name")]
        [Required(ErrorMessage = "A name is required.")]
        public string Name { get; init; } = string.Empty;

        [JsonPropertyName("value")]
        public object? Value { get; init; }

        [JsonPropertyName("questionMetadata")]
        public ApplicationQuestionMetadataDto? QuestionMetadata { get; init; }
    }

    /// <summary>
    /// Represents a submitted file field within the generic application payload.
    /// </summary>
    public sealed record ApplicationSubmissionFileDto
    {
        [JsonPropertyName("fieldId")]
        [Required(ErrorMessage = "A fieldId is required.")]
        public string FieldId { get; init; } = string.Empty;

        [JsonPropertyName("name")]
        [Required(ErrorMessage = "A name is required.")]
        public string Name { get; init; } = string.Empty;

        [JsonPropertyName("fileName")]
        [Required(ErrorMessage = "A fileName is required.")]
        public string FileName { get; init; } = string.Empty;

        [JsonPropertyName("contentType")]
        [Required(ErrorMessage = "A contentType is required.")]
        public string ContentType { get; init; } = string.Empty;

        [JsonPropertyName("base64")]
        [Required(ErrorMessage = "A base64 payload is required.")]
        [Base64String(ErrorMessage = "The base64 payload is invalid.")]
        public string Base64 { get; init; } = string.Empty;
    }

    /// <summary>
    /// Represents the generic application submission response returned to the front end.
    /// </summary>
    public sealed record ApplicationSubmitResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; init; }

        [JsonPropertyName("applicationId")]
        public string? ApplicationId { get; init; }

        [JsonPropertyName("completionHash")]
        public string? CompletionHash { get; init; }

        [JsonPropertyName("submissionId")]
        public string? SubmissionId { get; init; }

        [JsonPropertyName("candidateId")]
        public string? CandidateId { get; init; }

        [JsonPropertyName("message")]
        public string? Message { get; init; }

        [JsonPropertyName("nextAction")]
        public string? NextAction { get; init; }
    }

    /// <summary>
    /// Represents a provider-specific raw outbound payload generated from the generic application submission contract.
    /// </summary>
    public sealed record ApplicationRawSubmitPayloadResponse
    {
        [JsonPropertyName("rawPayload")]
        public string RawPayload { get; init; } = string.Empty;

        [JsonPropertyName("contentType")]
        public string ContentType { get; init; } = "text/plain";

        [JsonPropertyName("format")]
        public string? Format { get; init; }
    }
}
