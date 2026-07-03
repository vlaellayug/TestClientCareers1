using Ph.BasePackage.Models;

namespace Ph.BasePackage.Services
{
    public interface ICandidateDataService
    {
        /// <summary>
        /// A method to get the candidate applications
        /// </summary>
        Task<DataResponse<CandidateApplications>> GetCandidates(string? email, string? jobId);

        /// <summary>
        /// Returns true if the implementation supports returning a list of candidates
        /// </summary>
        bool SupportsCandidatesSearch { get; }
    }
}
