using System.Text.Json.Serialization;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.Api.Models
{
    /// <summary>
    /// Request model for generating a development-only mock application payload.
    /// </summary>
    public sealed record MockApplicationGenerationRequest
    {
        [JsonPropertyName("fillMode")]
        public string? FillMode { get; init; } = "required";

        [JsonPropertyName("languageCode")]
        public string? LanguageCode { get; init; }

        [JsonPropertyName("cvBase64")]
        public string? CvBase64 { get; init; }

        [JsonPropertyName("cvFileName")]
        public string? CvFileName { get; init; }

        [JsonPropertyName("cvContentType")]
        public string? CvContentType { get; init; }
    }

    /// <summary>
    /// Wrapped debug response describing a generated mock application submission payload.
    /// </summary>
    public sealed record MockApplicationGenerationResponse
    {
        [JsonPropertyName("provider")]
        public string Provider { get; init; } = string.Empty;

        [JsonPropertyName("jobId")]
        public string JobId { get; init; } = string.Empty;

        [JsonPropertyName("formId")]
        public string FormId { get; init; } = string.Empty;

        [JsonPropertyName("locale")]
        public string? Locale { get; init; }

        [JsonPropertyName("summary")]
        public MockApplicationGenerationSummaryDto Summary { get; init; } = new();

        [JsonPropertyName("warnings")]
        public IReadOnlyList<string> Warnings { get; init; } = [];

        [JsonPropertyName("submission")]
        public ApplicationSubmitRequest Submission { get; init; } = new();
    }

    /// <summary>
    /// Wrapped debug response describing the result of submitting a generated mock application payload.
    /// </summary>
    public sealed record MockApplicationSubmitResponse
    {
        [JsonPropertyName("provider")]
        public string Provider { get; init; } = string.Empty;

        [JsonPropertyName("jobId")]
        public string JobId { get; init; } = string.Empty;

        [JsonPropertyName("formId")]
        public string FormId { get; init; } = string.Empty;

        [JsonPropertyName("locale")]
        public string? Locale { get; init; }

        [JsonPropertyName("submission")]
        public ApplicationSubmitRequest Submission { get; init; } = new();

        [JsonPropertyName("result")]
        public ApplicationSubmitResponse Result { get; init; } = new();
    }

    /// <summary>
    /// Compact summary of a generated mock application submission.
    /// </summary>
    public sealed record MockApplicationGenerationSummaryDto
    {
        [JsonPropertyName("sectionCount")]
        public int SectionCount { get; init; }

        [JsonPropertyName("repeatableSectionCount")]
        public int RepeatableSectionCount { get; init; }

        [JsonPropertyName("generatedValueCount")]
        public int GeneratedValueCount { get; init; }

        [JsonPropertyName("generatedFileCount")]
        public int GeneratedFileCount { get; init; }

        [JsonPropertyName("requiredFieldCount")]
        public int RequiredFieldCount { get; init; }

        [JsonPropertyName("generatedRequiredFieldCount")]
        public int GeneratedRequiredFieldCount { get; init; }

        [JsonPropertyName("lookupSourcesUsed")]
        public IReadOnlyList<string> LookupSourcesUsed { get; init; } = [];

        [JsonPropertyName("generatedSectionIds")]
        public IReadOnlyList<string> GeneratedSectionIds { get; init; } = [];
    }
}
