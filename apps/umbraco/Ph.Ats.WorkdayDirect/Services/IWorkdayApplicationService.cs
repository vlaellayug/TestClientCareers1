using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Soap.Models;
using Ph.Ats.WorkdayDirect.Soap.Models.Apply;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Service for working with Workday applications
    /// </summary>
    public interface IWorkdayApplicationService
    {
        /// <summary>
        /// Takes a candidate application data model and generates the SOAP XML that can be submitted to Workday
        /// </summary>
        /// <param name="candidateApplicationData">The candidate application</param>
        /// <param name="languageCode">The language context</param>
        /// <returns>XML string</returns>
        Task<string> GenerateCandidateRequestXmlAsync(CandidateApplicationData candidateApplicationData, string? languageCode = null, CancellationToken ct = default);

        /// <summary>
        /// PUTs a candidate application into Workday
        /// </summary>
        /// <param name="application">The application</param>
        /// <param name="languageCode">The language context (determines which API client/token to use)</param>
        /// <returns>Response</returns>
        Task<SoapResponse<PutCandidateResponse>> SubmitApplicationAsync(CandidateApplicationData application, string? languageCode = null, CancellationToken ct = default);

        /// <summary>
        /// Checks if a candidate has already applied for a specific job requisition
        /// </summary>
        /// <param name="candidateReference">The candidate WID</param>
        /// <param name="jobRequisitionId">The job reference</param>
        /// <param name="languageCode">The language context</param>
        /// <returns>Status</returns>
        Task<CandidateApplicationStatus> CheckIfCandidateHasAppliedForJob(string candidateReference, string jobRequisitionId, string? languageCode = null, CancellationToken ct = default);
    }
}