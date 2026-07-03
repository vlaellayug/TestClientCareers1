using Ph.Ats.Workday.Models;
using Ph.Ats.Workday.Services;
using Ph.BasePackage.Models;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.WorkdayGts
{
    /// <summary>
    /// Service responsible for getting new jobs from ATS (in this case Workday)
    /// </summary>
    public sealed class WorkdayVacancyService : IExternalDataService<WorkdayImportModel>
    {
        private readonly IWorkdayJobService workdayJobService;

        public WorkdayVacancyService(IWorkdayJobService workdayJobService)
        {
            this.workdayJobService = workdayJobService ?? throw new ArgumentNullException(nameof(workdayJobService));
        }

        /// <summary>
        /// Gets the new vacancies from Workday
        /// </summary>
        /// <returns>New Workday vacancies</returns>
        public async Task<DataResponse<WorkdayImportModel>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            return await workdayJobService.GetAllJobs(cancellationToken);
        }
    }
}
