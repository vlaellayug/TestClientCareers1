using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Workday.Models;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.SignalR;
using Ph.SignalR.Hubs;
using System.Text.Json;

namespace Ph.Ats.Workday.Services
{
    /// <summary>
    /// Service for pulling in all job data from a Workday RaaS
    /// </summary>
    public sealed class WorkdayJobService : IWorkdayJobService, IAtsConfigService, IRawAtsResponseService
    {
        private readonly IWorkdayReportClient workdayReportClient;
        private readonly ILogger<WorkdayJobService> logger;
        private readonly IImportHubClientService hubClientService;
        private readonly IOptions<WorkdayAtsConfig> workDayConfig;

        public WorkdayJobService(IWorkdayReportClient workdayReportClient, ILogger<WorkdayJobService> logger, IImportHubClientService hubClientService, IOptions<WorkdayAtsConfig> workDayConfig)
        {
            this.workdayReportClient = workdayReportClient ?? throw new ArgumentNullException(nameof(workdayReportClient));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.workDayConfig = workDayConfig ?? throw new ArgumentNullException(nameof(workDayConfig));
        }

        /// <summary>
        /// Gets all jobs from Workday RaaS
        /// </summary>
        /// <returns>A collection of jobs</returns>
        public async Task<DataResponse<WorkdayImportModel>> GetAllJobs(CancellationToken cancellationToken = default)
        {
            DataResponse<WorkdayImportModel> result = new();

            try
            {
                var response = await workdayReportClient.GetJobData(cancellationToken);

                if (response.Success)
                {
                    result.Data = response.Model.WhereNotNull().ToList();
                }
                else
                {
                    var message = $"Error retrieving Workday job report from endpoint {workDayConfig.Value.JobReportUrl} using {workDayConfig.Value.GetAuthenticationDisplay()} - {(int)response.StatusCode}: {response.StatusReason}";

                    result.Alerts.Add(new AlertModel(AlertType.Danger, message));

                    if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        result.Alerts.Add(new AlertModel(AlertType.Danger, "It is likely that the Workday credentials you supplied are no longer valid - perhaps due to password expiration?"));
                    }

                    if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        result.Alerts.Add(new AlertModel(AlertType.Danger, "It is likely that the Workday report you requested does not exist at the URL in the config"));
                    }
                }
            }
            catch (Exception ex)
            {
                var message = $"Fatal error calling the Workday GetJobsReport service at {workDayConfig.Value.JobReportUrl}";

                result.Alerts.Add(new AlertModel(AlertType.Danger, message));
                result.Alerts.Add(new AlertModel(AlertType.Danger, ex.Message));

                await logger.LiveLogErrorAsync(hubClientService, message, ex);
            }

            return result;
        }

        /// <summary>
        /// Gets the unmodified underlying ATS content response
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> GetRawAtsResponse(CancellationToken cancellationToken) => await workdayReportClient.GetRawResponse(cancellationToken);

        public bool SupportsRawResponse => true;

        /// <summary>
        /// Gets the report URL
        /// </summary>
        public string EndpointUrl => workDayConfig.Value.GetEndpointUrl();

        /// <summary>
        /// Gets the report username / refresh token
        /// </summary>
        public string Username => workDayConfig.Value.GetConfiguredIdentity();

        /// <summary>
        /// Gets the config as JSON
        /// </summary>
        public string GetConfigJson() => JsonSerializer.Serialize(workDayConfig.Value);
    }
}
