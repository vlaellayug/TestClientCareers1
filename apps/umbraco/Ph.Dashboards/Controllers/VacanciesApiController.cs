using System.Net.Mime;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Dashboards.Sections;
using Ph.EasyApply.Api.Logging;
using Ph.EasyApply.Api.Logging.Models;
using Ph.Geocoding.Services;
using Ph.Import.Core;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    [PluginController(VacanciesSettings.SectionName)]
    public sealed class VacanciesApiController : UmbracoAuthorizedJsonController
    {
        private readonly IDashboardContentService dashboardContentService;
        private readonly IDashboardMaintenanceService dashboardMaintenanceService;
        private readonly IOptions<ImportConfig> importConfig;
        private readonly IJobXmlFeedService jobXmlFeedService;
        private readonly IImportLogService importLogService;
        private readonly IApplicationLogStorageService applicationLogStorageService;
        private readonly IGeoCacheService geoCacheService;

        public VacanciesApiController(IOptions<ImportConfig> importConfig, IDashboardContentService dashboardContentService, IDashboardMaintenanceService dashboardMaintenanceService,
            IJobXmlFeedService jobXmlFeedService, IImportLogService importLogService, IApplicationLogStorageService applicationLogStorageService, IGeoCacheService geoCacheService)
        {
            this.importConfig = importConfig;
            this.dashboardContentService = dashboardContentService;
            this.dashboardMaintenanceService = dashboardMaintenanceService;
            this.jobXmlFeedService = jobXmlFeedService;
            this.importLogService = importLogService;
            this.applicationLogStorageService = applicationLogStorageService;
            this.geoCacheService = geoCacheService;
        }

        /// <summary>
        /// This is the internal endpoint called by the dashboard to run the update. It passes the import key along.
        /// </summary>
        /// <param name="forceUpdate">True to force an update (rewrites every job regardless of hash).</param>
        /// <param name="user">Optional email of user triggering update</param>
        /// <param name="bypassSummarySkip">True for the &quot;Full Update&quot; dashboard mode — re-fetches every detail but hash compare still gates writes. Ignored when <paramref name="forceUpdate"/> is true (force implies full).</param>
        /// <returns>A redirect to the actual endpoint that then returns the response</returns>
        [HttpGet]
        public RedirectResult UpdateVacancies(bool forceUpdate = false, string? user = null, bool bypassSummarySkip = false)
        {
            return Redirect(new Uri($"/Umbraco/Surface/JobImport/RunImport?key={importConfig.Value.RunKey}&forceUpdate={forceUpdate}&bypassSummarySkip={bypassSummarySkip}&json=true&user={user}", UriKind.Relative).ToString());
        }

        /// <summary>
        /// Gets all vacancies
        /// </summary>
        /// <returns>A list of vacancies</returns>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/VacanciesApi/GetVacancies?page=1
        /// </remarks>
        public async Task<DashboardVacanciesResponse> GetVacancies(int page = 1, int pageSize = 50, string search = "", CancellationToken cancellationToken = default)
        {
            return await dashboardContentService.GetVacancies(page, pageSize, search, cancellationToken);
        }

        /// <summary>
        /// Gets config values
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/VacanciesApi/GetConfig
        /// </remarks>
        public DashboardConfig GetConfig()
        {
            return dashboardMaintenanceService.GetImportConfig();
        }

        /// <summary>
        /// Gets the value of the search state
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/VacanciesApi/GetSearchState
        /// </remarks>
        [Produces(MediaTypeNames.Application.Json)]
        public object? GetSearchState()
        {
            return dashboardMaintenanceService.GetSearchState();
        }

        /// <summary>
        /// Regenerates the JSON for the lookup values
        /// </summary>
        /// <returns>A list of alerts</returns>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/VacanciesApi/RegenerateLookups
        /// </remarks>
        [HttpPost]
        public async Task<IEnumerable<AlertModel>> RegenerateLookups(CancellationToken cancellationToken = default)
        {
            return await dashboardMaintenanceService.RegenerateLookups(Request, cancellationToken);
        }

        /// <summary>
        /// Regenerates the JSON for the lookup values
        /// </summary>
        /// <returns>A list of alerts</returns>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/VacanciesApi/ClearJobCache
        /// </remarks>
        [HttpPost]
        public async Task<IEnumerable<AlertModel>> ClearJobCache(CancellationToken cancellationToken = default)
        {
            return await dashboardMaintenanceService.ClearJobCache(cancellationToken);
        }

        /// <summary>
        /// Verifies the job cache and deletes any jobs that are not in the current jobs set. This requires getting all jobs and therefore can take time.
        /// </summary>
        /// <returns>A list of alerts</returns>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/VacanciesApi/VerifyJobCache
        /// </remarks>
        [HttpPost]
        public async Task<IEnumerable<AlertModel>> VerifyJobCache(CancellationToken cancellationToken = default)
        {
            return await dashboardMaintenanceService.VerifyJobCache(cancellationToken);
        }

        /// <summary>
        /// Gets the JSON output of the job import log
        /// </summary>
        /// <returns>The import log JSON</returns>
        /// <remarks>
        /// /Umbraco/backoffice/Vacancies/VacanciesApi/GetImportLog
        /// </remarks>
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<IActionResult> GetImportLog(CancellationToken cancellationToken = default)
        {
            string logContent = await dashboardMaintenanceService.GetImportLog(cancellationToken);
            return Content(logContent);
        }

        /// <summary>
        /// Gets the JSON for the historical import log, arranged by date and entries for that date
        /// </summary>
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<Dictionary<DateTime, ImportLogEntryList[]>> GetImportLogHistory()
        {
            return await importLogService.GetLogsListGroupedByDate();
        }

        [Produces(MediaTypeNames.Application.Json)]
        public async Task<ImportLogEntry?> GetImportLogHistoryById(int id)
        {
            return await importLogService.GetById(id);
        }

        /// <summary>
        /// Gets the JSON for a single job from Azure index
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <returns>JSON</returns>
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<string> GetAzureJobJsonById(string id, CancellationToken cancellationToken = default)
        {
            return await dashboardContentService.GetJobJsonById(id, cancellationToken);
        }

        /// <summary>
        /// Gets the JSON for the ATS configuration
        /// </summary>
        /// <returns>JSON</returns>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        public string GetAtsConfig()
        {
            return dashboardMaintenanceService.GetAtsConfig();
        }

        /// <summary>
        /// Gets the JSON for a single job from ATS (if supported). The <see cref="IJobJsonService"/> implementation defines whether it does or not.
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <returns>JSON</returns>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<string> GetAtsJobJsonById(string id, CancellationToken cancellationToken = default)
        {
            return await dashboardContentService.GetAtsJobJsonById(id, cancellationToken);
        }

        /// <summary>
        /// Gets whether the configured <see cref="IJobJsonService"/> supports retieving the JSON for a job detail
        /// </summary>
        /// <returns>True or false</returns>
        [HttpGet]
        public bool SupportsAtsJobJson() => dashboardContentService.SupportsAtsJobJson();

        /// <summary>
        /// Clears the XML cache directory. Note this can't clear stuff cached in the CDN.
        /// </summary>
        /// <returns>A list of alerts</returns>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/VacanciesApi/ClearXmlCache
        /// </remarks>
        [HttpPost]
        public async Task<IEnumerable<AlertModel>> ClearXmlCache(CancellationToken cancellationToken = default)
        {
            bool deleted = await jobXmlFeedService.DeleteXmlCacheAsync(cancellationToken);

            var results = new List<AlertModel>();

            if (deleted)
            {
                results.Add(new AlertModel(AlertType.Success, $"Deleted the XML cache directory ({jobXmlFeedService.XmlCacheDirectory}). Note this won't delete any XML cached in the Front Door CDN or browser cache."));

            }
            else
            {
                results.Add(new AlertModel(AlertType.Danger, $"An error occured attempting to delete the XML cache direcory at {jobXmlFeedService.XmlCacheDirectory}. Please check the Umbraco logs for more details."));
            }

            return results;
        }

        /// <summary>
        /// Clears the geocoding cache on disk (used when geocoding job locations during import).
        /// </summary>
        /// <returns>A list of alerts</returns>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/VacanciesApi/ClearGeoCache
        /// </remarks>
        [HttpPost]
        public async Task<IEnumerable<AlertModel>> ClearGeoCache(CancellationToken cancellationToken = default)
        {
            bool deleted = await geoCacheService.DeleteCacheAsync(cancellationToken);

            var results = new List<AlertModel>();

            if (deleted)
            {
                results.Add(new AlertModel(AlertType.Success, $"Deleted the geocoding cache ({geoCacheService.CacheDirectory}). It will be rebuilt from the geocoding API on the next import."));
            }
            else
            {
                results.Add(new AlertModel(AlertType.Danger, $"An error occured attempting to delete the geocoding cache at {geoCacheService.CacheDirectory}. Please check the Umbraco logs for more details."));
            }

            return results;
        }

        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/VacanciesApi/GetCacheInfo?id=r12345
        /// </remarks>
        [HttpGet]
        public async Task<CacheInfoResponse> GetCacheInfo(string id) => await this.dashboardContentService.GetCachedJobInfo(id);

        /// <summary>
        /// Deleted the disk cache for the job with the given Id
        /// </summary>
        /// <param name="id">The job id</param>
        [HttpPost]
        public async Task DeleteCachedJob(string id, CancellationToken cancellationToken = default) => await this.dashboardContentService.DeleteCachedJob(id, cancellationToken);

        /// <summary>
        /// Gets any integration data JSON
        /// </summary>
        /// <returns>JSON or an empty string</returns>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<string> GetIntegrationJson() => await dashboardContentService.GetIntegrationJson();

        /// <summary>
        /// gets any custom fields JSON
        /// </summary>
        /// <returns>JSON or an empty string</returns>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<string> GetCustomFieldsJson() => await dashboardContentService.GetCustomFieldsJson();

        /// <summary>
        /// Gets whether the ATS supports returning integration data
        /// </summary>
        /// <returns>True if it does; otherwise false</returns>
        [HttpGet]
        public bool SupportsIntegrationJson() => dashboardContentService.SupportsIntegrationInformation();

        /// <summary>
        /// Gets any application data JSON
        /// </summary>
        /// <returns>JSON or an empty string</returns>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<DataResponse<JobApplication>> GetApplications([FromQuery] int max = 50, string? applicationId = null, string? jobId = null, CancellationToken cancellationToken = default)
            => await dashboardContentService.GetApplications(max, applicationId, jobId, cancellationToken);

        /// <summary>
        /// Gets whether the ATS supports returning application data
        /// </summary>
        /// <returns>True if it does; otherwise false</returns>
        [HttpGet]
        public bool SupportsApplications() => dashboardContentService.SupportsApplicationsList();

        /// <summary>
        /// Gets any candidate data JSON by searching via email
        /// </summary>
        /// <returns>JSON or an empty string</returns>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<DataResponse<CandidateApplications>> GetCandidates([FromQuery] string? email, string? jobId) => await dashboardContentService.GetCandidates(email, jobId);

        /// <summary>
        /// Gets whether the ATS supports search by candidates via email
        /// </summary>
        /// <returns>True if it does; otherwise false</returns>
        [HttpGet]
        public bool SupportsCandidateSearch() => dashboardContentService.SupportsCandidatesSearch();

        /// <summary>
        /// Gets whether the ATS supports a raw job search
        /// </summary>
        /// <returns>True if it does; otherwise false</returns>
        [HttpGet]
        public bool SupportsJobsSearch() => dashboardContentService.SupportsAtsJobSearch();

        /// <summary>
        /// Performs a "raw" ATS job search, returning raw JSON
        /// </summary>
        /// <returns>JSON or an empty string</returns>
        [HttpGet]
        public async Task<DataResponse<AtsJob>> SearchAtsJobs([FromQuery] string? id, string? reference, string? keyword) => await dashboardContentService.SearchAtsJobsAsync(id, reference, keyword);

        /// <summary>
        /// Gets whether the implementation supports integration checks
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public bool SupportsIntegrationChecks() => dashboardContentService.SupprtsIntegrationChecks();

        /// <summary>
        /// Gets any integration checks for testing the current configuration and connection to the ATS.
        /// </summary>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<List<IntegrationCheck>> GetIntegrationChecks() => await dashboardContentService.GetIntegrationChecks();

        /// <summary>
        /// Gets aggregated data for the Application Logs dashboard charts and metrics.
        /// </summary>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        [HttpGet]
        public async Task<IActionResult> GetApplicationLogDashboardData([FromQuery] int daysBack = 30, CancellationToken ct = default)
        {
            var toUtc = DateTime.UtcNow;

            // We floor the 'from' date to midnight
            var fromUtc = toUtc.Date.AddDays(-daysBack);

            var dashboardData = await applicationLogStorageService.GetDashboardDataBatchAsync(fromUtc, toUtc, ct: ct);

            return Ok(dashboardData);
        }

        /// <summary>
        /// Searches the raw application log table.
        /// </summary>
        /// <summary>
        /// Searches the raw application log table.
        /// </summary>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<IActionResult> SearchApplicationLogs([FromQuery] ApplicationLogSearchQuery query, CancellationToken ct = default)
        {
            var results = await applicationLogStorageService.SearchAsync(query, ct);
            return Ok(results);
        }

        /// <summary>
        /// Gets the historical aggregated monthly totals.
        /// </summary>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<IActionResult> GetMonthlyTotals(CancellationToken ct = default)
        {
            var totals = await applicationLogStorageService.GetMonthlyTotalsAsync(ct);
            return Ok(totals);
        }

        /// <summary>
        /// Gets the historical aggregated errors for a specific month.
        /// </summary>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<IActionResult> GetMonthlyErrors([FromQuery] int year, [FromQuery] int month, CancellationToken ct = default)
        {
            var errors = await applicationLogStorageService.GetMonthlyErrorsAsync(year, month, ct);
            return Ok(errors);
        }

        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        public async Task<IActionResult> GetCurrentMonthTotals(CancellationToken ct)
        {
            var mtd = await applicationLogStorageService.GetCurrentMonthTotalsAsync(ct);
            return Ok(mtd);
        }

        /// <summary>
        /// Gets a distinct list of error codes for the search dropdown.
        /// </summary>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        [ResponseCache(Duration = 60)]
        public async Task<IActionResult> GetApplicationLogErrorCodes(CancellationToken ct = default)
        {
            var codes = await applicationLogStorageService.GetDistinctErrorCodesAsync(ct);
            return Ok(codes);
        }

        /// <summary>
        /// Gets a distinct list of language codes for the search dropdown.
        /// </summary>
        [HttpGet]
        [Produces(MediaTypeNames.Application.Json)]
        [ResponseCache(Duration = 60)]
        public async Task<IActionResult> GetApplicationLogLanguageCodes(CancellationToken ct = default)
        {
            var codes = await applicationLogStorageService.GetDistinctLanguageCodesAsync(ct);
            return Ok(codes);
        }

        [HttpGet()]
        [Produces(MediaTypeNames.Text.Csv)]
        public async Task<IActionResult> ExportLogs([FromQuery] ApplicationLogSearchQuery query)
        {
            // For exports, if they provide dates, ensure they are floored to the Date property
            if (query.ToDate.HasValue) query.ToDate = query.ToDate.Value.Date;
            if (query.FromDate.HasValue) query.FromDate = query.FromDate.Value.Date;

            var logs = await applicationLogStorageService.GetExportDataAsync(query);

            var builder = new StringBuilder();
            builder.AppendLine("Date (UTC),Status,Job ID,Job Ref,Language,Error Code,Error Message,Upstream Status,Session ID");

            foreach (var log in logs)
            {
                var line = new[]
                {
                    log.ApplyDateUtc.ToString("yyyy-MM-dd HH:mm:ss"),
                    log.Status == "S" ? "Success" : "Error",
                    EscapeCsvField(log.JobId),
                    EscapeCsvField(log.JobRef),
                    EscapeCsvField(log.LangCode),
                    EscapeCsvField(log.ErrorCode),
                    EscapeCsvField(log.ErrorMessage),
                    log.UpstreamStatus?.ToString() ?? "",
                    EscapeCsvField(log.SubmissionGroupId)
                };

                builder.AppendLine(string.Join(",", line));
            }

            var fileName = $"ApplicationLogs_{DateTime.Now:yyyyMMdd}.csv";
            return File(Encoding.UTF8.GetBytes(builder.ToString()), "text/csv", fileName);
        }

        private static string EscapeCsvField(string? field)
        {
            if (string.IsNullOrEmpty(field)) return "";

            // If the field contains quotes, commas, or newlines, it MUST be quoted.
            // Standard CSV escaping for a quote is to double it up ("").
            if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
            {
                return $"\"{field.Replace("\"", "\"\"")}\"";
            }

            return field;
        }
    }
}
