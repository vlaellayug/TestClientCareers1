using Microsoft.AspNetCore.Mvc;
using Ph.Ats.Workday.Models;
using Ph.Rest;

namespace Ph.Ats.Workday.Services
{
    /// <summary>
    /// Fetches Workday RaaS data and exposes validation and raw-response helpers.
    /// </summary>
    public interface IWorkdayReportClient
    {
        /// <summary>
        /// Gets Workday jobs.
        /// </summary>
        Task<ResponseWrapper<IEnumerable<WorkdayImportModel>>> GetJobData(CancellationToken cancellationToken);

        /// <summary>
        /// Validates the report endpoint and authentication.
        /// </summary>
        Task<ResponseWrapper<IEnumerable<WorkdayImportModel>>> ValidateReportEndpointAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Gets the raw response from the ATS.
        /// </summary>
        Task<IActionResult> GetRawResponse(CancellationToken cancellationToken);
    }
}
