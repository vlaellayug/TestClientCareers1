using Ph.BasePackage.Models;
using Ph.Import.Core.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Retrieves content around a job for display in the dashboard
    /// </summary>
    public interface IDashboardContentService
    {
        /// <summary>
        /// Gets the JSON for a job from the ATS
        /// </summary>
        /// <param name="id">The job Id</param>
        /// <returns>JSON</returns>
        Task<string> GetAtsJobJsonById(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the JSON for a job from the site (Azure / GTS etc)
        /// </summary>
        /// <param name="id">The job Id</param>
        /// <returns>JSON</returns>
        Task<string> GetJobJsonById(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the vacancies to show on the dashboard
        /// </summary>
        /// <param name="page">The page number</param>
        /// <param name="pageSize">The number of jobs per page</param>
        /// <param name="search">The search term</param>
        Task<DashboardVacanciesResponse> GetVacancies(int page = 1, int pageSize = 50, string search = "", CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets whether the configured ATS can return indvidual job JSON
        /// </summary>
        /// <returns></returns>
        bool SupportsAtsJobJson();

        /// <summary>
        /// Gets info about the cache status of the job (eg. if it's cached to disk)
        /// </summary>
        /// <param name="id">The job Id/param>
        Task<CacheInfoResponse> GetCachedJobInfo(string id);

        /// <summary>
        /// Used to delete the cached job JSON
        /// </summary>
        /// <param name="id">The job Id</param>
        Task DeleteCachedJob(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets whether the ATS supports extended integration information
        /// </summary>
        bool SupportsIntegrationInformation();

        /// <summary>
        /// Gets any extended integration information
        /// </summary>
        Task<string> GetIntegrationJson();

        /// <summary>
        /// Gets any custom fields
        /// </summary>
        Task<string> GetCustomFieldsJson();

        /// <summary>
        /// Gets whether the ATS supports integration checks
        /// </summary>
        /// <returns></returns>
        bool SupprtsIntegrationChecks();

        /// <summary>
        /// Gets any integration checks for testing the current configuration and connection to the ATS.
        /// </summary>
        Task<List<IntegrationCheck>> GetIntegrationChecks();

        /// <summary>
        /// Gets whether the ATS supports returning application data
        /// </summary>
        bool SupportsApplicationsList();

        /// <summary>
        /// Gets any application data
        /// </summary>
        /// <param name="max">The maximum records to fetch</param>
        Task<DataResponse<JobApplication>> GetApplications(int max, string? applicationId, string? jobId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets whether the ATS supports searching candidates
        /// </summary>
        bool SupportsCandidatesSearch();

        /// <summary>
        /// Gets any candidate application data
        /// </summary>
        Task<DataResponse<CandidateApplications>> GetCandidates(string? email, string? jobId);

        /// <summary>
        /// Gets whether we support a raw ATS job search
        /// </summary>
        public bool SupportsAtsJobSearch();

        /// <summary>
        /// Used to perform a raw ATS job search
        /// </summary>
        /// <returns>JSON</returns>
        Task<DataResponse<AtsJob>> SearchAtsJobsAsync(string? id, string? reference, string? keyword, CancellationToken cancellationToken = default);
    }
}