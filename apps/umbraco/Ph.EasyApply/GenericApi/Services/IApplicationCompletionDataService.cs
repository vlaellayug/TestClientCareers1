using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.GenericApi.Services
{
    /// <summary>
    /// Stores short-lived application completion data for post-submit experiences.
    /// </summary>
    public interface IApplicationCompletionDataService
    {
        /// <summary>
        /// Stores the completion data for a successful application submission.
        /// </summary>
        Task<string> StoreAsync(string applicationId, ApplicationSubmitRequest request, ApplicationSubmitResponse response, string? languageCode, CancellationToken ct);
    }
}
