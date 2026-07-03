using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.GenericApi.Services
{
    /// <summary>
    /// Coordinates the application API and delegates provider work to the configured source and adapter.
    /// </summary>
    public interface IApplicationApiOrchestrator
    {
        /// <summary>
        /// Gets the application form definition for the supplied job.
        /// </summary>
        Task<ApplicationFormResponse> GetFormAsync(string jobId, string? languageCode, CancellationToken ct);

        /// <summary>
        /// Resolves a generic lookup source.
        /// </summary>
        Task<ApplicationLookupResponse> ResolveLookupAsync(string sourceKey, ApplicationLookupRequest request, string? languageCode, CancellationToken ct);

        /// <summary>
        /// Performs a generic validation request.
        /// </summary>
        Task<ApplicationValidationResponse> ValidateAsync(string validatorKey, ApplicationValidationRequest request, string? languageCode, CancellationToken ct);

        /// <summary>
        /// Gets the current application status for a candidate and job pair.
        /// </summary>
        Task<ApplicationStatusResponse> GetStatusAsync(string candidateId, string jobId, string? languageCode, CancellationToken ct);

        /// <summary>
        /// Submits a generic application request.
        /// </summary>
        Task<ApplicationSubmitResponse> SubmitAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct);

        /// <summary>
        /// Generates the raw provider-specific payload that would be submitted for a generic application request.
        /// </summary>
        Task<ApplicationRawSubmitPayloadResponse> GenerateRawPayloadAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct);
    }
}
