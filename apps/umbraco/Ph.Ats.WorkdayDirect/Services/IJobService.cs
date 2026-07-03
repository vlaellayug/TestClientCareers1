using Ph.Ats.WorkdayDirect.Models;
using Ph.BasePackage.Models;

namespace Ph.Ats.WorkdayDirect.Services
{
    public interface IJobService
    {
        /// <summary>
        /// Gets all open jobs by amalgamating various services to get a definitive list of jobs for a specific language.
        /// </summary>
        /// <returns>A response containing the jobs</returns>
        Task<DataResponse<WorkdayJob>> GetAllJobsAsync(string? languageCode = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all jobs in all available languages, grouping the jobs by ID so each job is available in all languages
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<DataResponse<WorkdayJobGroup>> GetAllJobsGroupedByLanguageAsync(CancellationToken cancellationToken = default);
    }
}