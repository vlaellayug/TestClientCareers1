using Ph.Ats.SuccessFactors.Models;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Used to process job applications in SuccessFactors.
    /// </summary>
    public interface ISapApplicationService
    {
        /// <summary>
        /// Creates a new job application in SuccessFactors.
        /// </summary>
        /// <param name="application">The job application data</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>A response, that contains the success or error data</returns>
        Task<ResponseWrapper<SapODataSingleResponse<ApplicationCreateResult>, SapODataErrorResponse>> CreateJobApplicationAsync(JobApplicationCreate application, CancellationToken cancellationToken = default);

        // The new orchestrator method for the controller
        Task<ResponseWrapper<SapODataSingleResponse<ApplicationCreateResult>, SapODataErrorResponse>> CreateJobApplicationAsync(JobApplicationRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Checks whether a candidate has already applied for a specific job requisition.
        /// </summary>
        Task<ExistingApplicationCheckResult> CheckCandidateHasAppliedAsync(string candidateId, string jobId, string? locale = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Builds and serializes the raw job application payload that would be submitted to SuccessFactors.
        /// </summary>
        Task<string> GenerateRawJobApplicationPayloadAsync(JobApplicationRequest request, CancellationToken cancellationToken = default);
    }
}
