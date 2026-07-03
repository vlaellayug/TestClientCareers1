using Ph.Ats.Lever.Models;
using Ph.Ats.Lever.Services;
using Ph.BasePackage.Models;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.Lever
{
    /// <summary>
    /// Service responsible for getting new jobs from Lever ATS
    /// </summary>
    public sealed class LeverVacancyService : IExternalDataService<LeverJob>
    {
        private readonly LeverJobService jobDataService;

        public LeverVacancyService(LeverJobService jobService)
        {
            jobDataService = jobService ?? throw new ArgumentNullException(nameof(jobService));
        }

        /// <summary>
        /// Gets the new vacancies from Lever
        /// </summary>
        /// <returns>New vacancies</returns>
        public async Task<DataResponse<LeverJob>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            return await jobDataService.GetAllJobs(cancellationToken);
        }
    }
}
