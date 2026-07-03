using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;
using Ph.BasePackage.Models;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.SuccessFactors
{
    /// <summary>
    /// Service responsible for getting new job requisitions from ATS (in this case SuccessFactors)
    /// </summary>
    public sealed class SapRequisitionService : IExternalDataService<JobRequisition>
    {
        private readonly VacancyService jobService;

        public SapRequisitionService(VacancyService sapJobService)
        {
            this.jobService = sapJobService ?? throw new ArgumentNullException(nameof(sapJobService));
        }

        /// <summary>
        /// Gets the new vacancies from SuccessFactors
        /// </summary>
        /// <returns>New SuccessFactors vacancies</returns>
        public async Task<DataResponse<JobRequisition>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            DataResponse<JobRequisition> jobs = new()
            {
                Data = await this.jobService.GetAllJobsAsync(cancellationToken)
            };

            return jobs;
        }
    }
}
