using Ph.Ats.SuccessFactors.Models;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// SuccessFactors candidate service
    /// </summary>
    public interface ISapCandidateService
    {
        /// <summary>
        /// Creates a new candidate in SuccessFactors
        /// </summary>
        /// <param name="candidate">The candidate to create</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>A response, that when successful contains the new candidate data</returns>
        Task<ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse>> CreateCandidateAsync(CandidateCreate candidate, CancellationToken cancellationToken = default);

        /// <summary>
        /// Finds a candidate by various parameters
        /// </summary>
        /// <param name="req">The candidate find request</param>
        /// <param name="strict">Whether to use strict or loose matching (default)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>A matching candidate, or null if not found</returns>
        Task<CandidateWithAddress?> FindCandidateAsync(CandidateFindRequest req, bool strict = false, CancellationToken cancellationToken = default);

        /// <summary>
        /// Resolves whether to reuse an existing candidate or create a new one, including internal match confidence details.
        /// </summary>
        /// <param name="candidate">The candidate to resolve</param>
        /// <param name="candidateId">The candidate Id if present</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>The resolved candidate information and internal confidence metadata.</returns>
        Task<CandidateResolutionResult> ResolveCandidateAsync(CandidateCreate candidate, string? candidateId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Checks for an existing candidate (using <see cref="FindCandidateAsync(CandidateFindRequest, bool, CancellationToken)"/> and creates one if not found
        /// </summary>
        /// <param name="candidate">The candidate to check or create</param>
        /// <param name="candidateId">The candidate Id if present</param>
        /// <param name="cancellationToken">An optional cancellation token</param>
        /// <returns>A new candidate, or null if there is an issue</returns>
        Task<CandidateCreateResult?> FindOrCreateCandidateAsync(CandidateCreate candidate, string? candidateId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Fetches basic single candidate information by candidate ID
        /// </summary>
        /// <param name="id">The candidate Id</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>The basic candidate data</returns>
        Task<CandidateBasic?> GetCandidateBasicByIdAsync(string id, CancellationToken cancellationToken = default);
    }
}
