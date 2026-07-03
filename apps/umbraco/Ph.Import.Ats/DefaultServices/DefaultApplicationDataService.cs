using Ph.BasePackage.Models;
using Ph.BasePackage.Services;

namespace Ph.Import.Ats.DefaultServices
{
    /// <summary>
    /// Default implementation of the integration service that does nothing
    /// </summary>
    public class DefaultApplicationDataService : IApplicationsService
    {
        public bool SupportsApplicationsList => false;

        Task<DataResponse<JobApplication>> IApplicationsService.GetDashboardApplications(int max, string? jobId, string? applicationId, CancellationToken ct)
        {
            throw new NotImplementedException();
        }
    }
}
