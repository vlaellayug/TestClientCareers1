using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
namespace Ph.EasyApply.Abstractions.Services
{
    /// <summary>
    /// Represents an ATS-specific adapter that normalizes provider behavior into the generic application contract.
    /// </summary>
    public interface IApplicationProviderAdapter
    {
        /// <summary>
        /// Gets the provider handled by this adapter.
        /// </summary>
        ApplicationFormProvider Provider { get; }

        /// <summary>
        /// Builds the generic application form contract for the supplied form source data.
        /// </summary>
        /// <param name="sourceData">
        /// The data used to help build the form
        /// </param>
        /// <param name="content">
        /// The CMS managed content to add to the form
        /// </param>
        Task<ApplicationFormResponse> GetFormAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct);

        /// <summary>
        /// Resolves a lookup source for the supplied request.
        /// </summary>
        /// <param name="sourceKey">The key for the lookup</param>
        /// <param name="request">The request payload</param>
        /// <param name="languageCode">The optional language code</param>
        Task<ApplicationLookupResponse> ResolveLookupAsync(string sourceKey, ApplicationLookupRequest request, string? languageCode, CancellationToken ct);

        /// <summary>
        /// Performs a server-side validation operation for the supplied request.
        /// </summary>
        /// <param name="validatorKey">
        /// The name of the key used to find the correct validator
        /// </param>
        /// <param name="request">The request payload</param>
        /// <param name="languageCode">The optional language code</param>
        Task<ApplicationValidationResponse> ValidateAsync(string validatorKey, ApplicationValidationRequest request, string? languageCode, CancellationToken ct);

        /// <summary>
        /// Checks whether the candidate has already applied for the supplied job.
        /// </summary>
        Task<ApplicationStatusResponse> GetStatusAsync(string candidateId, string jobId, string? languageCode, CancellationToken ct);

        /// <summary>
        /// Submits a normalized application payload to the underlying ATS.
        /// </summary>
        /// <param name="request">The application being submitted</param>
        /// <param name="languageCode">The optional language code</param>
        Task<ApplicationSubmitResponse> SubmitAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct);

        /// <summary>
        /// Generates the raw outbound payload that would be sent to the underlying ATS for the supplied application.
        /// </summary>
        /// <param name="request">The application payload to transform.</param>
        /// <param name="languageCode">The optional language code.</param>
        Task<ApplicationRawSubmitPayloadResponse> GenerateRawPayloadAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct);
    }
}
