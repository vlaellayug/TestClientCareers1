using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.SmartRecruiters.HttpRest;
using Ph.Ats.SmartRecruiters.Models;
using Ph.Ats.SmartRecruiters.Models.Json.Posting;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Rest;
using Ph.SignalR;
using Ph.SignalR.Hubs;
using System.Text.Json;

namespace Ph.Ats.SmartRecruiters.Services
{
    /// <summary>
    /// Service for retrieving job postings from public SmartRecruiters API
    /// See https://developers.smartrecruiters.com/docs/posting-api
    /// </summary>
    /// <remarks>
    /// This is no longer used for this project
    /// </remarks>
    public sealed class PostingService : SmartServiceBase, IJobJsonService, IAtsConfigService
    {
        public PostingService(SmartRestClient restClient, ILogger<PostingService> logger, IOptions<SmartConfig> config, IImportHubClientService hubClientService) : base(restClient, logger, config, hubClientService)
        {
        }

        /// <summary>
        /// Gets a segment of partial listing postings (maxium of 100)
        /// </summary>
        /// <param name="limit">The limit (max 100)</param>
        /// <param name="offset">An offset to start from</param>
        /// <returns>A list of partial postings wrapped in a response</returns>
        public async Task<ResponseWrapper<PostingResponse>> GetPostingsList(int limit = 100, int offset = 0, CancellationToken cancellationToken = default)
        {
            var qs = new Dictionary<string, StringValues>()
            {
                { "limit", limit.ToString() },
                { "offset", offset.ToString() },
            };

            return await restClient.Get<PostingResponse>($"v1/companies/{config.Value.CompanyIdentifier}/postings", qs, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Gets ALL partial postings list, recrusively
        /// </summary>
        /// <returns>A list of all listing postings</returns>
        public async Task<List<Content>> GetAllPostingsList(CancellationToken cancellationToken = default)
        {
            var jobs = new List<Content>(100);

            await AddJobsRecursive(jobs, limit: 100, offset: 0, iteration: 0, cancellationToken: cancellationToken);

            return jobs;
        }

        /// <summary>
        /// Gets the full details of a single posting
        /// </summary>
        /// <param name="id">The identifier</param>
        /// <param name="includeJson">Whether to include the raw JSON as part of the response</param>
        /// <returns>Full details of one posting</returns>
        public async Task<ResponseWrapper<PostingDetail>> GetPostingDetailById(string id, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await restClient.Get<PostingDetail>($"v1/companies/{config.Value.CompanyIdentifier}/postings/{id}", includeJson: includeJson, cancellationToken);
        }

        /// <summary>
        /// Gets ALL postings with full details. This is what we use to get all jobs.
        /// </summary>
        /// <returns>A list of posting detail items</returns>
        /// <remarks>
        /// This gets all partial listings recrursively then asynchronously (in parallel) gets the detail for each one. It's quite intensive, but quick :)
        /// </remarks>
        public async Task<DataResponse<PostingDetail>> GetAllPostingsWithDetails(CancellationToken cancellationToken = default)
        {
            var result = new DataResponse<PostingDetail>();

            await hubClientService.SendInfoAlertAsync($"About to get partial jobs from Posting API over a maximum of {config.Value.MaxIterations} iterations...", cancellationToken);

            var partialJobs = await GetAllPostingsList(cancellationToken);

            int partialJobCount = partialJobs.Count;

            var jobs = new List<PostingDetail>(partialJobs.Count);

            await hubClientService.SendSuccessAlertAsync($"Returned {partialJobCount} partial jobs from Posting API. Now to get details...", cancellationToken);

            if (partialJobs.Count < config.Value.MinExpectedJobs)
            {
                result.Alerts.Add(new AlertModel(AlertType.Danger, $"Warning! Only {partialJobCount} jobs were returned which is less than expected {config.Value.MinExpectedJobs}, when trying to get all partial postings from Postings API for company '{config.Value.CompanyIdentifier}'. This indicates an API or configuration problem so we will abandon."));
                return result;
            }

            var postingTasks = new List<Task>(partialJobCount);

            foreach (var partialJob in partialJobs)
            {
                postingTasks.Add(GetPostingDetailById(partialJob.Id, cancellationToken: cancellationToken));
            }

            await Task.WhenAll(postingTasks);

            foreach (var task in postingTasks)
            {
                if (task.IsCompleted)
                {
                    if (task.Status == TaskStatus.RanToCompletion)
                    {
                        var taskResult = ((Task<ResponseWrapper<PostingDetail>>)task).Result;

                        if (taskResult.Success)
                        {
                            jobs.Add(taskResult.Model);
                        }
                        else
                        {
                            await logger.LiveLogWarningAsync(hubClientService, $"Could not retrieve full job posting details: {taskResult.ErrorMessage} : API Error {taskResult.ErrorModel}");
                        }
                    }
                    else
                    {
                        if (task.Exception != null)
                        {
                            await logger.LiveLogErrorAsync(hubClientService, $"The task {task.Id} to get a Posting Detail failed with status {task.Status}", task.Exception);
                        }
                        else
                        {
                            await logger.LiveLogWarningAsync(hubClientService, $"The task {task.Id} to get a Posting Detail failed with status: {task.Status}");
                        }
                    }
                }

                double percent = jobs.Count / (double)partialJobCount;

                if (jobs.Count % 1000 == 0)
                {
                    await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Import: Fetched {jobs.Count} / {partialJobCount} ({percent:P}) of job details from SmartRecruiters..."), logger);
                }
                else if (jobs.Count % 100 == 0)
                {
                    await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Import: Fetched {jobs.Count} / {partialJobCount} ({percent:P}) of job details from SmartRecruiters..."), null);
                }
            }

            result.Data = jobs;
            return result;
        }

        /// <summary>
        /// Gets all postings, grouped by reference, so jobs in same language should be grouped together.
        /// </summary>
        /// <returns>Postings grouped by reference. Each posting should be a distinct language.</returns>
        public async Task<DataResponse<PostingDetailGrouped>> GetAllPostingsWithDetailsGrouped(CancellationToken cancellationToken = default)
        {
            var response = new DataResponse<PostingDetailGrouped>();

            var jobs = await GetAllPostingsWithDetails(cancellationToken);

            if (jobs.HasData)
            {
                var jobsGrouped = jobs.Data.GroupBy(x => x.RefNumber).ToList();

                var postings = new List<PostingDetailGrouped>(jobsGrouped.Count);

                foreach (var group in jobsGrouped)
                {
                    postings.Add(new PostingDetailGrouped()
                    {
                        Reference = group.Key,
                        Postings = group
                    });
                }

                response.Data = postings;
            }

            return response;
        }

        /// <summary>
        /// Gets ALL postings with full details, one after another
        /// </summary>
        /// <returns>A list of posting detail items</returns>
        /// <remarks>
        /// This gets all partial listings recrursively then synchronously gets the detail for each one. It's much slower than the parallel version, but less intensive on the old HTTPs. Not currently used.
        /// </remarks>
        public async Task<IEnumerable<PostingDetail>> GetAllPostingsWithDetailSynchronous(CancellationToken cancellationToken = default)
        {
            var partialJobs = await GetAllPostingsList(cancellationToken);

            var jobs = new List<PostingDetail>(partialJobs.Count);

            if (partialJobs.Count < 1)
            {
                await logger.LiveLogWarningAsync(hubClientService, "No jobs were returned when trying to get all partial postings...");
            }

            foreach (var partialJob in partialJobs)
            {
                var fullJobResponse = await GetPostingDetailById(partialJob.Id, cancellationToken: cancellationToken);

                if (fullJobResponse.Success)
                {
                    jobs.Add(fullJobResponse.Model);
                }
                else
                {
                    await logger.LiveLogWarningAsync(hubClientService, $"Could not retrieve full job details from {partialJob.Ref}: {fullJobResponse.ErrorMessage} : API Error {fullJobResponse.ErrorModel}");
                }
            }

            return jobs;
        }

        private async Task AddJobsRecursive(List<Content> jobs, int limit, int offset, int iteration, CancellationToken cancellationToken = default)
        {
            var response = await GetPostingsList(limit, offset, cancellationToken: cancellationToken);

            if (response.Success)
            {
                jobs.AddRange(response.Model.Postings);

                if (jobs.Count < response.Model.TotalFound && ++iteration < config.Value.MaxIterations)
                {
                    await AddJobsRecursive(jobs, limit, offset += limit, iteration, cancellationToken);
                }
            }
        }

        /// <summary>
        /// We support getting a single job
        /// </summary>
        public bool SupportsJobJson => true;

        /// <summary>
        /// Gets a single job JSON by Id
        /// </summary>
        /// <param name="id">The job Id</param>
        /// <returns>The job as JSON</returns>
        public async Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default)
        {
            var response = await GetPostingDetailById(id, true, cancellationToken);

            return response.Json ?? string.Empty;
        }

        /// <summary>
        /// Gets the API endpoint
        /// </summary>
        public string EndpointUrl => config.Value.ApiBaseUri.ToString();

        /// <summary>
        /// Gets the company identifier
        /// </summary>
        public string Username => config.Value.CompanyIdentifier;

        /// <summary>
        /// Gets the config as JSON
        /// </summary>
        public string GetConfigJson() => JsonSerializer.Serialize(config.Value);


        public bool SupportsJobSearch => true;

        public async Task<DataResponse<AtsJob>> SearchJobsAsync(string? id, string? reference, string? keyword, CancellationToken ct)
        {
            DataResponse<AtsJob> response = new();

            if (!string.IsNullOrEmpty(reference))
            {
                response.Alerts.Add(new AlertModel(AlertType.Danger, "Sorry, searching by reference isn't supported by the Posting API"));
                return response;
            }

            if (!string.IsNullOrEmpty(id))
            {
                var jobResponse = await GetPostingDetailById(id, cancellationToken: ct);

                if (jobResponse.Success)
                {
                    response.Data = jobResponse.Model.AsEnumerableOfOne().Select(j =>
                    new AtsJob()
                    {
                        Id = j.Id,
                        Reference = j.RefNumber,
                        Title = j.Title,
                        Created = j.ReleasedDate,
                        Status  = j.Active.HasValue ? j.Active.Value ? "Active" : "Inactive" : string.Empty,
                        Visibility = j.Visibility ?? string.Empty,
                        Location = $"{j.Location?.City} {j.Location?.Country}",
                    }).ToList();
                }
                else
                {
                    response.Alerts.Add(new AlertModel(AlertType.Warning, jobResponse.ErrorMessage ?? jobResponse.ErrorModel?.Message ?? $"No job found with id of {id}"));
                }

                return response;
            }

            var qs = new Dictionary<string, StringValues>()
            {
                { "q", keyword },
                { "limit", "100" }
            };

            var jobsearch = await restClient.Get<PostingResponse>($"v1/companies/{config.Value.CompanyIdentifier}/postings", qs, cancellationToken: ct);

            if (jobsearch.Success)
            {
                response.Data = jobsearch.Model.Postings.Select(j => new AtsJob()
                {
                    Id = j.Id,
                    Reference = j.RefNumber,
                    Title = j.Name,
                    Created = j.ReleasedDate,
                    Status  = string.Empty,
                    Visibility = j.Visibility ?? string.Empty,
                    Location = $"{j.Location?.City} {j.Location?.Country}",
                }).ToList();

                if (response.Data.Count == 100)
                {
                    response.Alerts.Add(new AlertModel(AlertType.Info, "Note only the first 100 results are returned"));
                }
            }
            else
            {
                response.Alerts.Add(new AlertModel(AlertType.Warning, $"No jobs found with title containing '{keyword}'"));
            }

            return response;
        }
    }
}
