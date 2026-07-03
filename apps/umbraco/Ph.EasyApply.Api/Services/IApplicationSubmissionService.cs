using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.Api.Services
{
    /// <summary>
    /// Coordinates the HTTP-facing generic application submission flow.
    /// </summary>
    public interface IApplicationSubmissionService
    {
        Task<ApplicationSubmitResponse> SubmitAsync(ApplicationSubmitRequest request, string? languageCode, string submissionGroupId, CancellationToken ct);
    }
}
