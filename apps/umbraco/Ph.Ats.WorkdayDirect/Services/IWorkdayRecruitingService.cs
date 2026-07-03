using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Soap.Models.Recruiting.GetQuestionnairesResponse;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Service that calls the Workday recruiting service endpoint
    /// </summary>
    public interface IWorkdayRecruitingService
    {
        /// <summary>
        /// Gets all job postings (a posting is part of a job requisition that is targeted at a specific board)
        /// </summary>
        Task<List<WorkdayPosting>> GetAllJobPostingsAsync(int countPerPage = SoapServiceBase.DefaultPageSize, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all requisitions
        /// </summary>
        Task<List<WorkdayJob>> GetAllRequisitionsAsync(int countPerPage = SoapServiceBase.DefaultPageSize, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all evergreen requisitions
        /// </summary>
        Task<List<WorkdayJob>> GetEvergreenRequisitionsAsync(int countPerPage = SoapServiceBase.DefaultPageSize, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a single requisition by reference
        /// </summary>
        /// <param name="reference">The workday reference eg. R-00015</param>
        /// <returns>Workday job</returns>
        Task<WorkdayJob?> GetRequisitionByReferenceAsync(string reference, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a single evergreen requisition by reference
        /// </summary>
        /// <param name="reference">The workday Evergeen reference eg. E-00001</param>
        /// <returns>Workday job</returns>
        Task<WorkdayJob?> GetEvergreenRequisitionByReferenceAsync(string reference, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a 'raw' questionnaries response. This isn't generally used as we favour the <see cref="IQuestionnaireService"/> for this.
        /// </summary>
        Task<Get_Questionnaires_Response> GetAllQuestionnairesAsync(int countPerPage = SoapServiceBase.DefaultPageSize, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a list of candidate applications for a given candidate WID
        /// </summary>
        /// <param name="candidateReference">The candidate WID reference</param>
        /// <returns>The matching applications</returns>
        Task<CandidateApplications?> GetCandidateApplicationsByCandidateAsync(string candidateReference, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the candidate details for a given candidate WID
        /// </summary>
        /// <param name="candidateReference">The candidate WID reference</param>
        /// <param name="languageCode">The language code for the request.</param>
        /// <param name="cancellationToken">A cancellation token for the async operation.</param>
        /// <returns>A <see cref="CandidateDetails"/> object representing the candidate's details.</returns>
        Task<CandidateDetails?> GetCandidateDetailsByCandidateAsync(string candidateReference, string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Used to check connectivity to Workday and to check if there are any requisitions
        /// </summary>
        Task<List<WorkdayJob>> GetRequisitionsCheckAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        Task<CandidateDetails?> GetCandidateDetailsByEmailAsync(string emailAddress, string? languageCode = null, CancellationToken cancellationToken = default);

        Task<CandidateApplications?> GetCandidateApplicationsByEmailAsync(string emailAddress, string? languageCode = null, CancellationToken cancellationToken = default);

    }
}