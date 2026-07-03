using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.Workday.HttpRest;
using Ph.Ats.Workday.Models;
using Ph.Ats.Workday.Models.Json;
using Ph.BasePackage.Models;
using Ph.Rest;
using Ph.SignalR;
using Ph.SignalR.Hubs;

namespace Ph.Ats.Workday.Services.Json
{
    /// <summary>
    /// This is a service for getting JSON data from a remote Workday endpoint (secured by oAuth) and then deserializing it to an object
    /// </summary>
    /// <remarks>
    /// Utilises <see cref="Rest"/> project for token management
    /// </remarks>
    public sealed class JsonHttpService : IWorkdayReportClient
    {
        private readonly IOptions<WorkdayAtsConfig> config;
        private readonly ILogger<JsonHttpService> logger;
        private readonly IImportHubClientService hubClientService;
        private readonly WorkdayRestClient restClient;
        private readonly JsonJobMapperService reportJobMapperService;

        public JsonHttpService(WorkdayRestClient restClient, JsonJobMapperService reportJobMapperService, IOptions<WorkdayAtsConfig> workdayConfig, ILogger<JsonHttpService> logger, IImportHubClientService hubClientService)
        {
            config = workdayConfig ?? throw new ArgumentNullException(nameof(workdayConfig));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.reportJobMapperService = reportJobMapperService ?? throw new ArgumentNullException(nameof(reportJobMapperService));

        }

        /// <summary>
        /// Gets the Workday data as JSON and deserialises to <see cref="WorkdayImportModel"/>
        /// </summary>
        /// <returns>A response containing the collection of import models</returns>
        public async Task<ResponseWrapper<IEnumerable<WorkdayImportModel>>> GetJobData(CancellationToken cancellationToken)
        {
            var wrapper = new ResponseWrapper<IEnumerable<WorkdayImportModel>>();

            try
            {
                var qs = new Dictionary<string, StringValues>()
                {
                    { "format", "json" }
                };

                var response = await restClient.Get<JsonReportData>(config.Value.JobReportUrl, qs, cancellationToken: cancellationToken);

                wrapper.StatusCode = response.StatusCode;
                wrapper.StatusReason = response.StatusReason;
                wrapper.Success = response.Success;

                await hubClientService.SendAlertAsync(new AlertModel(AlertType.Success, $"Request to endpoint {config.Value.JobReportUrl} for {typeof(JsonReportData)} returned {response.StatusCode}: {response.StatusReason}"), cancellationToken);

                if (response.Success)
                {
                    var entries = response.Model?.ReportEntries;

                    if (entries != null && entries.Length > 0)
                    {
                        var mappedJobs = new List<WorkdayImportModel>(entries.Length);

                        foreach (var entry in entries)
                        {
                            var mappedJob = await reportJobMapperService.ConvertToJobImportModelAsync(entry, cancellationToken);

                            if (mappedJob != null)
                            {
                                mappedJobs.Add(mappedJob);
                            }
                        }

                        wrapper.Model = mappedJobs;
                    }
                    else
                    {
                        wrapper.Model = [];
                    }

                    return wrapper;
                }
                else
                {
                    await hubClientService.SendErrorAlertAsync($"JSON Request to {config.Value.ServiceName} failed ({response.StatusCode} {response.StatusReason})", cancellationToken: cancellationToken);
                    logger.LogError("JSON Request to {service} failed ({code} {reason})", config.Value.ServiceName, response.StatusCode, response.StatusReason);
                }
            }
            catch (WebException ex)
            {
                await logger.LiveLogErrorAsync(hubClientService, $"JSON Request to {config.Value.ServiceName} failed with web exception {ex.Status}", ex);
            }
            catch (Exception ex)
            {
                await logger.LiveLogErrorAsync(hubClientService, "JSON Request failed with exception", ex);

                await hubClientService.SendErrorAlertAsync(ex.Message, cancellationToken: cancellationToken);

                if (ex.InnerException != null)
                {
                    logger.LogError(ex.InnerException, "JSON request to {serviceName} inner request inner exception", config.Value.ServiceName);
                }
            }

            return wrapper;
        }

        /// <summary>
        /// Validates that the Workday RaaS report endpoint is accessible and authenticated
        /// without downloading the full report body.
        /// </summary>
        /// <returns>A ResponseWrapper indicating success or failure, including the HTTP status code.</returns>
        public async Task<ResponseWrapper<IEnumerable<WorkdayImportModel>>> ValidateReportEndpointAsync(CancellationToken cancellationToken)
        {
            var wrapper = new ResponseWrapper<IEnumerable<WorkdayImportModel>>();

            try
            {
                string reportUrl = config.Value.GetEndpointUrl();

                var response = await restClient.Request<JsonReportData>(HttpMethod.Head, reportUrl, null, cancellationToken: cancellationToken);

                wrapper.StatusCode = response.StatusCode;
                wrapper.StatusReason = response.StatusReason;
                wrapper.Success = response.Success;

            }
            catch (Exception ex)
            {
                wrapper.Success = false;
                wrapper.StatusReason = ex.Message;
            }

            return wrapper;
        }

        /// <summary>
        /// Gets the "raw" JSON response from Workday for the dashboard
        /// </summary>
        public async Task<IActionResult> GetRawResponse(CancellationToken cancellationToken)
        {
            var qs = new Dictionary<string, StringValues>()
            {
                { "format", "json" }
            };

            var response = await restClient.Get<JsonReportData>(config.Value.JobReportUrl, qs, includeJson: true, cancellationToken: cancellationToken);

            if (response.Success)
            {
                var bytes = Encoding.UTF8.GetBytes(response.Json ?? string.Empty);
                var result = new FileContentResult(bytes, "application/json")
                {
                    FileDownloadName = "Workday.json"
                };
                return result;
            }
            else
            {
                throw new InvalidOperationException(response.ErrorMessage);
            }
        }
    }
}
