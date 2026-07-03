using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.Greenhouse.HttpRest;
using Ph.Ats.Greenhouse.Models;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Rest;
using System.Text;
using System.Text.Json;
using System.Web;

namespace Ph.Ats.Greenhouse.Services
{
    /// <summary>
    /// Service that retrieves jobs from the Greenhouse Job Board API
    /// </summary>
    public sealed class GreenhouseJobBoardService : IJobJsonService, IAtsConfigService, IRawAtsResponseService, IGreenhouseJobBoardService
    {
        private readonly JobBoardRestClient restClient;
        private readonly IOptions<GreenhouseConfig> config;
        private readonly IOptions<FeaturesConfig> featuresConfig;

        /// <summary>
        /// Instantiates the service with the rest client responsible for fetching the data
        /// </summary>
        /// <param name="restClient">The job board rest client</param>
        public GreenhouseJobBoardService(JobBoardRestClient restClient, IOptions<GreenhouseConfig> config, IOptions<FeaturesConfig> featuresConfig)
        {
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.config = config;
            this.featuresConfig = featuresConfig;
        }

        /// <summary>
        /// Gets a collection of jobs
        /// </summary>
        /// <param name="content">Whether to include the full job description content (default is to)</param>
        /// <returns>A wrapper that contains a job list</returns>
        /// <remarks>See https://developers.greenhouse.io/job-board.html#list-jobs </remarks>
        /// https://boards-api.greenhouse.io/v1/boards/beamery/jobs?content=true
        public async Task<ResponseWrapper<JobListing>> GetAllJobs(bool content = true, CancellationToken cancellationToken = default)
        {
            var qs = new Dictionary<string, StringValues>()
            {
                { "content", content.ToString().ToLowerInvariant() }
            };

            return await restClient.Get<JobListing>("jobs", qs, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Gets the board name and details
        /// </summary>
        /// <returns>A wrapper that contains the board details</returns>
        /// <remarks>See https://developers.greenhouse.io/job-board.html#job-boards </remarks>
        public async Task<ResponseWrapper<BoardDetails>> GetBoardDetails(CancellationToken cancellationToken = default)
        {
            return await restClient.Get<BoardDetails>("", cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Gets a collection of departments
        /// </summary>
        /// <returns>A wrapper that contains a departments list</returns>
        /// <remarks>See https://developers.greenhouse.io/job-board.html#list-departments </remarks>
        public async Task<ResponseWrapper<DepartmentListing>> GetAllDepartments(CancellationToken cancellationToken = default)
        {
            var qs = new Dictionary<string, StringValues>()
            {
                { "render_as", "list" }
            };

            return await restClient.Get<DepartmentListing>("departments", qs, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Gets a collection of offices
        /// </summary>
        /// <returns>A wrapper that contains a departments list</returns>
        /// <remarks>See https://developers.greenhouse.io/job-board.html#list-offices </remarks>
        public async Task<ResponseWrapper<OfficeListing>> GetAllLocations(CancellationToken cancellationToken = default)
        {
            var qs = new Dictionary<string, StringValues>()
            {
                { "render_as", "list" }
            };

            return await restClient.Get<OfficeListing>("offices", qs, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Gets the details for a single job
        /// </summary>
        /// <param name="id">The Id of the job to retrieve</param>
        /// <param name="includePayTransparency">Whether to include questions for a custom application form</param>
        /// <param name="includeQuestions">Include pay transparency data</param>
        /// <param name="includeJson">Whether to include raw JSON in response</param>
        /// <returns>A job</returns>
        /// <remarks>See https://developers.greenhouse.io/job-board.html#retrieve-a-job</remarks>
        public async Task<ResponseWrapper<GreenhouseJob>> GetJobDetail(string id, bool includeQuestions = false, bool includePayTransparency = false, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            var qs = new Dictionary<string, StringValues>()
            {
                { "questions", includeQuestions.ToString().ToLowerInvariant() },
                { "pay_transparency", includePayTransparency.ToString().ToLowerInvariant() },
            };

            return await restClient.Get<GreenhouseJob>($"jobs/{HttpUtility.UrlEncode(id)}", qs, includeJson: includeJson, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Gets the job detail JSON for a given job ID with an option to include screening questions
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <param name="includeQuestions">Whether to include screening questions</param>
        /// <returns>The JSON</returns>
        public async Task<string> GetJobJsonAsync(string id, bool includeQuestions, CancellationToken cancellationToken = default)
        {
            var response = await GetJobDetail(id, includeQuestions: includeQuestions, includeJson: true, cancellationToken: cancellationToken);

            if (response.Success)
            {
                return response.Json ?? string.Empty;
            }
            else
            {
                return response.ErrorMessage ?? $"An error occured retrieving a job with the idea of {id}";
            }
        }

        /// <summary>
        /// Gets the job detail JSON for a given job ID
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <returns>The JSON</returns>
        public async Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default) => await GetJobJsonAsync(id, includeQuestions: featuresConfig.Value.ApplicationForms, cancellationToken: cancellationToken);

        /// <summary>
        /// Submits a job application for the give job ID
        /// </summary>
        /// <param name="id">The job ID being applied</param>
        /// <param name="json">The raw JSON to submit to the endpoint</param>
        public async Task<ResponseWrapper<ApplicationResponse>> SubmitApplication(string id, string json, CancellationToken cancellationToken = default)
        {
            var uri = config.Value.ApiBaseUri.Append($"/jobs/{HttpUtility.UrlEncode(id)}");

            var response = await restClient.PostJson<ApplicationResponse>(uri, json, cancellationToken: cancellationToken);

            return response;
        }

        public string GetConfigJson()
        {
            return JsonSerializer.Serialize(config.Value);
        }

        /// <summary>
        /// Returns true, as we do
        /// </summary>
        public bool SupportsJobJson => true;

        /// <summary>
        /// Gets the API endpoint URL
        /// </summary>
        public string EndpointUrl => config.Value.ApiBaseUri.ToString();

        public string Username => config.Value.ServiceName;

        /// <summary>
        /// ATS supports a "raw" dowload of data
        /// </summary>
        public bool SupportsRawResponse => true;

        /// <summary>
        /// Gets the raw JSON from Greenhouse
        /// </summary>
        public async Task<IActionResult> GetRawAtsResponse(CancellationToken cancellationToken)
        {
            var qs = new Dictionary<string, StringValues>()
            {
                { "content", "true" }
            };

            var response = await restClient.Get<JobListing>("jobs", qs, true, cancellationToken);

            if (response.Success)
            {
                var bytes = Encoding.UTF8.GetBytes(response.Json ?? string.Empty);
                var result = new FileContentResult(bytes, "application/json")
                {
                    FileDownloadName = "Greenhouse.json"
                };

                return result;
            }
            else
            {
                throw new InvalidOperationException(response.ErrorMessage);
            }
        }
        public bool SupportsJobSearch => true;

        /// <summary>
        /// Searches jobs for a given ID, referene or text string
        /// </summary>
        /// <param name="id">The Greenhouse ID</param>
        /// <param name="reference">The job ref</param>
        /// <param name="keyword">Optional keyword</param>
        /// <returns>A response containing the jobs</returns>
        public async Task<DataResponse<AtsJob>> SearchJobsAsync(string? id, string? reference, string? keyword, CancellationToken ct)
        {
            DataResponse<AtsJob> response = new();

            if (string.IsNullOrEmpty(id) && string.IsNullOrEmpty(reference) && string.IsNullOrEmpty(keyword))
            {
                response.Alerts.Add(new AlertModel(AlertType.Warning, "You must provide at least one of Id, Reference or Keyword"));
                return response;
            }

            List<GreenhouseJob> jobs = [];

            if (!string.IsNullOrEmpty(id))
            {
                var jobResponse = await GetJobDetail(id, cancellationToken: ct);

                if (jobResponse.Success)
                {
                    jobs.Add(jobResponse.Model);
                }
                else
                {
                    response.Alerts.Add(new AlertModel(AlertType.Danger, jobResponse.ErrorModel?.Message ?? jobResponse.ErrorMessage ?? $"Could not find a job with Id {id}"));
                }
            }

            if (jobs.Count == 0)
            {
                var qs = new Dictionary<string, StringValues>()
                {
                    { "content", "false" }
                };

                var jobsSearch = await restClient.Get<JobListing>("jobs", qs, cancellationToken: ct);

                if (jobsSearch.Success)
                {
                    jobs.AddRange(jobsSearch.Model.Jobs.Where(j => (!string.IsNullOrEmpty(reference) 
                    && (j.RequisitionId.InvariantEquals(reference) || j.InternalJobId.ToString().InvariantEquals(reference))) || (!string.IsNullOrEmpty(keyword) 
                    && j.Title.InvariantContains(keyword))));
                }
                else
                {
                    response.Alerts.Add(new AlertModel(AlertType.Danger, jobsSearch.ErrorModel?.Message ?? jobsSearch.ErrorMessage ?? $"Could not find a job matching search criteria"));
                }
            }

            if (jobs.Count > 0)
            {
                response.Data = jobs.Select(j => new AtsJob()
                {
                    Id = j.Id.ToString(),
                    Reference = j.RequisitionId,
                    Title = j.Title,
                    Updated = j.UpdatedDate,
                    Location = j.LocationFormatted(),
                }).ToList();
            }
            else
            {
                response.Alerts.Add(new AlertModel(AlertType.Warning, "No matching jobs found using Job Board API"));
            }

            return response;
        }
    }
}
