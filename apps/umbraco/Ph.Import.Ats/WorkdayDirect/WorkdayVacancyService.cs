using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Services;
using Ph.BasePackage.Models;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.WorkdayDirect
{
    /// <summary>
    /// Service responsible for getting new jobs from ATS (in this case Workday)
    /// </summary>
    public sealed class WorkdayVacancyService : IExternalDataService<WorkdayJobGroup>
    {
        private readonly IJobService workdayJobService;

        public WorkdayVacancyService(IJobService workdayJobService)
        {
            this.workdayJobService = workdayJobService ?? throw new ArgumentNullException(nameof(workdayJobService));
        }

        /// <summary>
        /// Gets the new vacancies from Workday
        /// </summary>
        /// <returns>New Workday vacancies</returns>
        public async Task<DataResponse<WorkdayJobGroup>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            return await workdayJobService.GetAllJobsGroupedByLanguageAsync(cancellationToken);
        }
    }
}
