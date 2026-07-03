using Ph.BasePackage.Models;
using Ph.Ats.Greenhouse.Models;
using Ph.Ats.Greenhouse.Services;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.Greenhouse
{
    /// <summary>
    /// Service responsible for getting new jobs from Greenhouse ATS
    /// </summary>
    public sealed class GreenhouseVacancyService : IExternalDataService<GreenhouseJob>
    {
        private readonly JobDataService jobDataService;

        public GreenhouseVacancyService(JobDataService jobService)
        {
            jobDataService = jobService ?? throw new ArgumentNullException(nameof(jobService));
        }

        /// <summary>
        /// Gets the new vacancies from Greenhouse
        /// </summary>
        /// <returns>New vacancies response</returns>
        public async Task<DataResponse<GreenhouseJob>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            return await jobDataService.GetAllJobs(cancellationToken);
        }
    }
}
