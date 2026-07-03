using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.GenericApi.Services
{
    /// <summary>
    /// Generates development-only mock application submission payloads from a live generic form contract.
    /// </summary>
    public interface IApplicationMockSubmissionGenerator
    {
        /// <summary>
        /// Generates a mock application submission payload for the supplied form.
        /// </summary>
        Task<ApplicationMockSubmissionResult> GenerateAsync(
            ApplicationFormResponse form,
            string? languageCode,
            MockApplicationFillMode fillMode,
            MockApplicationSubmissionOverrides? overrides,
            CancellationToken ct);
    }

    /// <summary>
    /// Represents the fill mode used for mock submission generation.
    /// </summary>
    public enum MockApplicationFillMode
    {
        Required = 0,
        All = 1
    }

    /// <summary>
    /// Request-specific overrides for mock submission generation.
    /// </summary>
    public sealed record MockApplicationSubmissionOverrides
    {
        public string? CvBase64 { get; init; }

        public string? CvFileName { get; init; }

        public string? CvContentType { get; init; }
    }

    /// <summary>
    /// Represents the result of a mock application payload generation run.
    /// </summary>
    public sealed record ApplicationMockSubmissionResult
    {
        public required string Provider { get; init; }

        public string? Locale { get; init; }

        public required ApplicationSubmitRequest Submission { get; init; }

        public IReadOnlyList<string> Warnings { get; init; } = [];

        public required ApplicationMockSubmissionSummary Summary { get; init; }
    }

    /// <summary>
    /// Summary information describing how a mock submission payload was generated.
    /// </summary>
    public sealed record ApplicationMockSubmissionSummary
    {
        public int SectionCount { get; init; }

        public int RepeatableSectionCount { get; init; }

        public int GeneratedValueCount { get; init; }

        public int GeneratedFileCount { get; init; }

        public int RequiredFieldCount { get; init; }

        public int GeneratedRequiredFieldCount { get; init; }

        public IReadOnlyList<string> LookupSourcesUsed { get; init; } = [];

        public IReadOnlyList<string> GeneratedSectionIds { get; init; } = [];
    }
}
