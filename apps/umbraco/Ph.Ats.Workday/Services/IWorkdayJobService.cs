using Ph.Ats.Workday.Models;
using Ph.BasePackage.Models;

namespace Ph.Ats.Workday.Services
{
    /// <summary>
    /// A service that returns all jobs from the configured Workday service
    /// </summary>
    public interface IWorkdayJobService
    {
        Task<DataResponse<WorkdayImportModel>> GetAllJobs(CancellationToken cancellationToken = default);
    }
}