using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Lever.Models;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.SignalR.Hubs;

namespace Ph.Ats.Lever.Services
{
    /// <summary>
    /// Service for pulling in job data from Lever data source
    /// </summary>
    public sealed class LeverJobService : IJobJsonService, IAtsConfigService, IRawAtsResponseService
    {
        private readonly LeverPostingService jobBoardService;
        private readonly ILogger<LeverPostingService> logger;
        private readonly IImportHubClientService hubClientService;
        private readonly IOptions<LeverConfig> config;

        /// <summary>
        /// Initializes a new instance of the <see cref="LeverJobService"/> class
        /// </summary>
        /// <param name="logger">The logging service</param>
        /// <param name="jobBoardService">The service to get jobs from the job board</param>
        public LeverJobService(ILogger<LeverPostingService> logger, LeverPostingService jobBoardService, IImportHubClientService hubClientService, IOptions<LeverConfig> config)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.jobBoardService = jobBoardService ?? throw new ArgumentNullException(nameof(jobBoardService));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.config = config;
        }

        public async Task<DataResponse<LeverJob>> GetAllJobs(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = new DataResponse<LeverJob>();

            var jobBoardResponse = await jobBoardService.GetAllJobs(cancellationToken: cancellationToken); // Gets the job posts from the Job Board API

            if (!jobBoardResponse.Success)
            {
                var content = jobBoardResponse.ToString();
                result.Alerts.Add(new AlertModel(AlertType.Danger, $"Error retrieving jobs from the Lever Job Board API for client '{config.Value.CompanyId}': {content}"));
                logger.LogError("Error retrieving jobs from the Lever Job Board API {content}", content);
            }
            else
            {
                await hubClientService.SendSuccessAlertAsync($"Retrieved jobs from the Lever Job Board API at {jobBoardResponse.RequestUrl}", cancellationToken);
                result.Data = jobBoardResponse.Model.ToList();
            }

            return result;
        }

        /// <summary>
        /// Gets a single job by Id
        /// </summary>
        /// <param name="id">the Lever job ID</param>
        /// <returns>A job (or null if not found)</returns>
        public async Task<LeverJob?> GetJobById(string id, CancellationToken cancellationToken = default)
        {
            var response = await jobBoardService.GetJobById(id, cancellationToken: cancellationToken);

            if (response.Success)
            {
                return response.Model;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Gets the raw JSON for a single job
        /// </summary>
        /// <param name="id">the Lever job ID</param>
        /// <returns>The JSON or an empty string if not found</returns>
        public async Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default)
        {
            var response = await jobBoardService.GetJobById(id, includeJson: true, cancellationToken: cancellationToken);

            if (response.Success)
            {
                return response.Json ?? string.Empty;
            }
            else
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Supports getting raw JSON for a job
        /// </summary>
        public bool SupportsJobJson => true;

        /// <summary>
        /// Gets the API endpoint URL
        /// </summary>
        public string EndpointUrl => config.Value.ApiBaseUri.ToString();

        /// <summary>
        /// Gets the API username (company ID)
        /// </summary>
        public string Username => config.Value.CompanyId;

        /// <summary>
        /// Supports returning a raw search response
        /// </summary>
        public bool SupportsRawResponse => true;

        /// <summary>
        /// Gets the configuration details as JSON
        /// </summary>
        /// <returns>JSON</returns>
        public string GetConfigJson() => JsonSerializer.Serialize(config.Value);

        /// <summary>
        /// Gets the raw jobs response
        /// </summary>
        /// <returns>JSON</returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task<IActionResult> GetRawAtsResponse(CancellationToken cancellationToken)
        {
            var response = await jobBoardService.GetAllJobs(includeJson: true, cancellationToken: cancellationToken);

            if (response.Success)
            {
                var bytes = Encoding.UTF8.GetBytes(response.Json ?? string.Empty);
                var result = new FileContentResult(bytes, "application/json")
                {
                    FileDownloadName = "Lever.json"
                };
                return result;
            }
            else
            {
                throw new InvalidOperationException(response.ErrorMessage);
            }
        }

        /// <summary>
        /// Gets we support an ATS job search
        /// </summary>
        public bool SupportsJobSearch => true;

        /// <summary>
        /// Performs an ATS job search
        /// </summary>
        /// <param name="id">The lever job ID</param>
        /// <param name="reference">Not supported</param>
        /// <param name="keyword">For basic title keyword search</param>
        /// <returns>A response</returns>
        public async Task<DataResponse<AtsJob>> SearchJobsAsync(string? id, string? reference, string? keyword, CancellationToken ct)
        {
            DataResponse<AtsJob> response = new();

            if (!string.IsNullOrEmpty(reference))
            {
                response.Alerts.Add(new AlertModel(AlertType.Warning, "This service doesn't support search by reference. Search by Id."));
                return response;
            }

            if (!string.IsNullOrEmpty(id))
            {
                var jobResponse = await jobBoardService.GetJobById(id, cancellationToken: ct);

                if (jobResponse.Success)
                {
                    response.Data = jobResponse.Model.AsEnumerableOfOne().Select(j => MapFromLeverJob(j)).ToList();
                }
                else
                {
                    response.Alerts.Add(new AlertModel(AlertType.Danger, jobResponse.ErrorModel?.Message ?? jobResponse.ErrorMessage ?? $"Could not find Lever job with id {id}"));
                }

                return response;
            }

            var jobsSearch = await jobBoardService.GetAllJobs(cancellationToken: ct);

            if (jobsSearch.Success)
            {
                var jobs = jobsSearch.Model;

                if (!string.IsNullOrEmpty(keyword))
                {
                    jobs = jobs.Where(j => j.Title.InvariantContains(keyword)); // doesn't support keyword search so we hack it
                }

                response.Data = jobs.Select(j => MapFromLeverJob(j)).ToList();
            }
            else
            {
                response.Alerts.Add(new AlertModel(AlertType.Danger, jobsSearch.ErrorModel?.Message ?? jobsSearch.ErrorMessage ?? $"Error searching jobs"));
            }

            return response;
        }

        private static AtsJob MapFromLeverJob(LeverJob job, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return new AtsJob()
            {
                Id = job.Id,
                Reference = string.Empty,
                Title = job.Title,
                Created = DateTimeOffset.FromUnixTimeMilliseconds(job.CreatedAt).DateTime,
                Location = job.Country
            };
        }
    }
}
