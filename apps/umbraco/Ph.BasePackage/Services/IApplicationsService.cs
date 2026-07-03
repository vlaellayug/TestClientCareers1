using Ph.BasePackage.Models;

namespace Ph.BasePackage.Services
{
    public interface IApplicationsService
    {
        /// <summary>
        /// A method to get the job applications for ATS that support this operation
        /// </summary>
        /// <remarks>
        /// The max amount to fetch
        /// </remarks>
        /// <returns>The raw JSON or an emtpy string if not found</returns>
        Task<DataResponse<JobApplication>> GetDashboardApplications(int max, string? applicationId, string? jobId, CancellationToken ct = default);

        /// <summary>
        /// Returns true if the implementation supports returning a list of applications
        /// </summary>
        bool SupportsApplicationsList { get; }
    }
}
