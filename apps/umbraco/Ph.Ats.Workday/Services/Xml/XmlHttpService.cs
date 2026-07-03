using System.Net;
using System.Net.Http.Headers;
using System.Xml.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Workday.Models;
using Ph.Ats.Workday.Models.Xml;
using Ph.Ats.Workday.Services.Auth;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;
using Ph.Rest;
using Ph.SignalR;
using Ph.SignalR.Hubs;

namespace Ph.Ats.Workday.Services.Xml
{
    /// <summary>
    /// This is a service for getting XML data from a remote endpoint (secured by basic authentication) and then deserializing it to an object
    /// You can also configure the <see cref="XmlFileService"/> for testing the XML when saved to a file
    /// </summary>
    public sealed class XmlHttpService : IWorkdayReportClient
    {
        private readonly IOptions<WorkdayAtsConfig> config;
        private readonly ILogger<XmlHttpService> logger;
        private readonly IImportHubClientService hubClientService;
        private readonly HttpClient httpClient;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly XmlJobMapperService reportJobMapperService;
        private readonly IWorkdayRequestAuthenticator requestAuthenticator;
        private static readonly XmlSerializer xmlSerializer = new(typeof(Report_Data));

        public XmlHttpService(HttpClient client, XmlJobMapperService reportJobMapperService, IOptions<WorkdayAtsConfig> workdayConfig, ILogger<XmlHttpService> logger, IImportHubClientService hubClientService,
            IWebHostEnvironment webHostEnvironment, IWorkdayRequestAuthenticator requestAuthenticator)
        {
            this.config = workdayConfig ?? throw new ArgumentNullException(nameof(workdayConfig));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.httpClient = client;
            this.requestAuthenticator = requestAuthenticator ?? throw new ArgumentNullException(nameof(requestAuthenticator));
            this.reportJobMapperService = reportJobMapperService ?? throw new ArgumentNullException(nameof(reportJobMapperService));
            this.webHostEnvironment = webHostEnvironment;
        }

        public async Task<ResponseWrapper<IEnumerable<WorkdayImportModel>>> GetJobData(CancellationToken cancellationToken)
        {
            var wrapper = new ResponseWrapper<IEnumerable<WorkdayImportModel>>();

            if (string.IsNullOrEmpty(config.Value.JobReportUrl))
            {
                throw new InvalidOperationException("The Workday Job Report URL cannot be empty - please check Workday section of appSettings.json");
            }

            string reportUrl = config.Value.GetEndpointUrl();

            try
            {
                await hubClientService.SendInfoAlertAsync($"Set HTTP client timeout to {httpClient.Timeout}...", cancellationToken);
                await hubClientService.SendInfoAlertAsync($"Requesting XML report from {reportUrl} using {config.Value.GetAuthenticationDisplay()}...", cancellationToken);

                using var request = new HttpRequestMessage(HttpMethod.Get, reportUrl);
                await AddRequestHeadersAsync(request, wrapper, cancellationToken);
                var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

                wrapper.StatusCode = response.StatusCode;
                wrapper.StatusReason = response.ReasonPhrase ?? response.StatusCode.ToString();
                wrapper.Success = false;

                logger.LogInformation("Request to endpoint {endpoint} using {authentication} for {type} returned {statusCode}: {statusReason}", reportUrl, config.Value.GetAuthenticationDisplay(), typeof(WorkdayImportModel), wrapper.StatusCode, wrapper.StatusReason);

                AlertType alertType = response.IsSuccessStatusCode ? AlertType.Success : AlertType.Danger;
                await hubClientService.SendAlertAsync(new AlertModel(alertType, $"Request to endpoint {reportUrl} using {config.Value.GetAuthenticationDisplay()} for type {typeof(WorkdayImportModel).Name} returned {wrapper.StatusCode}: {wrapper.StatusReason}"), cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    try
                    {
                        using (var stream = await response.Content.ReadAsStreamAsync(cancellationToken))
                        {
                            var model = (Report_Data?)xmlSerializer.Deserialize(stream);

                            var entries = model?.Report_Entry;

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

                            wrapper.Success = true;
                        }

                        // Ensure we await the final success alert if it is an async method
                        await hubClientService.SendAlertAsync(new AlertModel(AlertType.Success, $"Successfully deserialised Workday XML..."), cancellationToken);
                    }
                    catch (InvalidOperationException ex)
                    {
                        await hubClientService.SendErrorAlertAsync($"Error deserializing Workday XML to {typeof(Report_Data)}", cancellationToken: cancellationToken);
                        logger.LogError(ex, "Error deserializing Workday XML to {type}", typeof(Report_Data));

                        if (ex.InnerException != null)
                        {
                            await hubClientService.SendErrorAlertAsync(ex.InnerException.Message, cancellationToken: cancellationToken);
                            logger.LogError(ex.InnerException, "Deserialisation error for XML was {message}", ex.Message);
                        }
                    }
                }
                else
                {
                    string content = await response.Content.ReadAsStringAsync(cancellationToken);
                    await WriteDebugXml(content, cancellationToken);

                    await hubClientService.SendErrorAlertAsync(content, cancellationToken: cancellationToken);
                    logger.LogError("XML Request to {ServiceName} failed ({statusCode} {reasonPhrase}): {content}", config.Value.ServiceName, response.StatusCode, response.ReasonPhrase, content);
                }
            }
            catch (WebException ex)
            {
                await logger.LiveLogErrorAsync(hubClientService, $"XML Request to {config.Value.ServiceName} failed with web exception", ex);
            }
            catch (TaskCanceledException ex)
            {
                if (ex.CancellationToken == cancellationToken)
                {
                    await logger.LiveLogErrorAsync(hubClientService, $"XML Request to {config.Value.ServiceName} failed as the task was cancelled", ex);

                    if (ex.InnerException != null)
                    {
                        logger.LogError(ex.InnerException, "XML request to {serviceName} cancelled inner request inner exception", config.Value.ServiceName);
                        if (ex.InnerException.InnerException != null)
                        {
                            logger.LogError(ex.InnerException.InnerException, "XML request to {serviceName} cancelled deeper inner request inner exception", config.Value.ServiceName);
                        }
                    }
                }
                else
                {
                    await logger.LiveLogErrorAsync(hubClientService, $"XML Request to {config.Value.ServiceName} failed with probable timeout exception. You will need to increase the timeout from {config.Value.TimeoutMinutes} minutes in HttpClient. Set this in the Workday.TimeoutMinutes key in appSettings.", ex);
                    if (ex.InnerException != null)
                    {
                        logger.LogError(ex.InnerException, "XML request to {serviceName} inner request inner exception", config.Value.ServiceName);
                    }
                }

                await hubClientService.SendErrorAlertAsync(ex.Message, cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "XML Request for {ServiceName} to  failed with exception", config.Value.ServiceName);
                await hubClientService.SendErrorAlertAsync(ex.Message, cancellationToken: cancellationToken);
                if (ex.InnerException != null)
                {
                    logger.LogError(ex.InnerException, "XML request to {serviceName} inner request inner exception", config.Value.ServiceName);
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

                using var request = new HttpRequestMessage(HttpMethod.Head, reportUrl);
                await AddRequestHeadersAsync(request, wrapper, cancellationToken);
                var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

                // Populate the wrapper with the result
                wrapper.StatusCode = response.StatusCode;
                wrapper.StatusReason = response.ReasonPhrase ?? response.StatusCode.ToString();
                wrapper.Success = response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                wrapper.Success = false;
                wrapper.StatusReason = ex.Message;
            }

            return wrapper;
        }

        /// <summary>
        /// Gets the raw XML response from Workday for the dashboard
        /// </summary>
        public async Task<IActionResult> GetRawResponse(CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, config.Value.JobReportUrl);
            await AddRequestHeadersAsync(request, cancellationToken: cancellationToken);
            var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = new FileStreamResult(response.Content.ReadAsStream(cancellationToken), "text/xml")
            {
                FileDownloadName = "WorkdayRaaS.xml"
            };

            return result;
        }

        private async Task<string> WriteDebugXml(string xml, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(xml))
            {
                return string.Empty;
            }

            try
            {
                string directory = webHostEnvironment.MapPathPhDataRoot("Workday");

                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string xmlFilePath = Path.Combine(directory, "error.xml");

                await File.WriteAllTextAsync(xmlFilePath, xml, cancellationToken);

                await logger.LiveLogErrorAsync(hubClientService, $"Written error XML to {xmlFilePath} - check there for more details");

                return xmlFilePath;
            }
            catch (Exception ex)
            {
                await hubClientService.SendErrorAlertAsync($"Error writing XML : {ex.Message}", cancellationToken: cancellationToken);
                return string.Empty;
            }
        }

        private async Task AddRequestHeadersAsync(HttpRequestMessage request, ResponseWrapper<IEnumerable<WorkdayImportModel>>? wrapper = null, CancellationToken cancellationToken = default)
        {
            // Set headers on the REQUEST, not the client
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/xml"));
            request.Headers.AddHappydanceUserAgent();

            var token = await requestAuthenticator.ApplyAsync(request.Headers, httpClient, cancellationToken);

            if (wrapper != null && token != null)
            {
                wrapper.Token = token;
            }
        }
    }
}
