using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.SmartRecruiters.HttpRest;
using Ph.Ats.SmartRecruiters.Models;
using Ph.Ats.SmartRecruiters.Models.Json.JobsApi;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Rest;
using Ph.SignalR;
using Ph.SignalR.Hubs;
using System.Text.Json;

namespace Ph.Ats.SmartRecruiters.Services
{
    /// <summary>
    /// Service for gettings jobs from the Jobs API
    /// See https://developers.smartrecruiters.com/reference/job-api
    /// Note: This uses either the OAuth Client Credential flow or the API key. See the composer.
    /// </summary>
    public sealed class JobsService : SmartServiceBase, IJobJsonService, IAtsConfigService
    {
        private const int MaxBatchSize = 8; // the max concurrent requests to make to the API
        private const int MaxLimit = 100; // the max number of jobs the API can return from one request
        private const int BatchSize = 4; // the maximum concurrent requests we can make to the API - this has to be less than MaxBatchSize

        private static readonly List<string> StatusesToIgnore = ["CANCELLED", "ON_HOLD"]; // A list of statuses we don't want jobs to belong to. Not to be confused with separate PostingStatus flag!
        private const string RequiredPostingStatus = "PUBLIC"; // the posting status the job must be

        public JobsService(SmartRestClient restClient, ILogger<JobsService> logger, IOptions<SmartConfig> config, IImportHubClientService hubClientService) : base(restClient, logger, config, hubClientService)
        {
        }

        /// <summary>
        /// Gets a list of up to 100 jobs from Customer Jobs endpointPost
        /// <param name="limit">The maximum jobs to fetch (up to a limit of 100)</param>
        /// <param name="pageId">The page identifier - returned from a previous request</param>
        /// <returns>A response of jobs</returns>
        /// <remarks>
        /// See https://developers.smartrecruiters.com/reference/jobsall-1
        /// You may need to change these filters. Currently it is set to only get PUBLIC jobs. There is also a STATUS field. See docs.
        /// </remarks>
        public async Task<ResponseWrapper<JobsResponse>> GetJobsList(int limit = MaxLimit, string? pageId = null)
        {
            var qs = new Dictionary<string, StringValues>()
            {
                { "limit", limit.ToString() },
                { "pageId", pageId },
                { "postingStatus", RequiredPostingStatus }
            };

            return await restClient.Get<JobsResponse>($"jobs", qs);
        }

        /// <summary>
        /// Gets the full details of a single job
        /// </summary>
        /// <param name="id">The identifier</param>
        /// <param name="includeJson">Whether to include the raw JSON as part of the response</param>
        /// <returns>Full details of one job posting</returns>
        public async Task<ResponseWrapper<JobDetail>> GetJobDetailById(string id, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            var response = await restClient.Get<JobDetail>($"jobs/{id}", includeJson: includeJson, cancellationToken: cancellationToken);

            if (response.Success && response.HasModel && !string.IsNullOrEmpty(RequiredPostingStatus) && !response.Model.PostingStatus.InvariantEquals(RequiredPostingStatus))
            {
                response.Success = false;
                response.ErrorMessage = $"The job {id} exists but it's Posting Status is not {RequiredPostingStatus} it is {response.Model.PostingStatus} there it's not valid.";
            }
            else if (response.Success && response.HasModel && StatusesToIgnore.InvariantContains(response.Model.Status))
            {
                response.Success = false;
                response.ErrorMessage = $"The job {id} exists but it's Status is {response.Model.Status} which is in the ignore list.";
            }

            return response;
        }

        /// <summary>
        /// Gets ALL partial postings list, recrusively
        /// </summary>
        /// <returns>A list of all listing postings</returns>
        /// <remarks>This is limited by the value of <see cref="SmartConfig.MaxIterations"/> in config</remarks>
        public async Task<List<Content>> GetAllJobsList()
        {
            await hubClientService.SendAlertAsync(new AlertModel(AlertType.Info, $"Import: About to fetch jobs list over a maximum of {config.Value.MaxIterations} iterations from {config.Value.ApiBaseUri}..."));

            var jobs = new List<Content>(MaxLimit);

            await AddJobsRecursive(jobs, MaxLimit, null, 0);

            await logger.LiveLogSuccessAsync(hubClientService, $"Import: Initially fetched {jobs.Count} partial jobs list from SmartRecruiters...");

            jobs = jobs.Where(j => !StatusesToIgnore.InvariantContains(j.Status)).ToList();

            await logger.LiveLogSuccessAsync(hubClientService, $"Import: Pruned jobs to {jobs.Count} partial jobs by removing all jobs with ignored status of {string.Join(", ", StatusesToIgnore)}...");

            return jobs;
        }

        /// <summary>
        /// Gets ALL the job details
        /// </summary>
        /// <returns>A list of the full job details</returns>
        /// <remarks>
        /// This gets all partial job listings recrursively then gets the full details for each in turn - it's less intense than <see cref="GetAllJobsWithDetailsAsync(int)"/> but also slower
        /// </remarks>
        public async Task<IEnumerable<JobDetail>> GetAllJobsWithDetails(CancellationToken cancellationToken = default)
        {
            var partialJobs = await GetAllJobsList();

            var jobs = new List<JobDetail>(partialJobs.Count);

            if (partialJobs.Count < config.Value.MinExpectedJobs)
            {
                await logger.LiveLogWarningAsync(hubClientService, $"Warning! Only {partialJobs.Count} jobs were returned which is less than expected {config.Value.MinExpectedJobs}, when trying to get all partial postings! This indicates an API problem.");
                return [];
            }

            await hubClientService.SendSuccessAlertAsync($"Returned {partialJobs.Count} partial jobs from Posting API. Now to get details...", cancellationToken);

            foreach (var partialJob in partialJobs)
            {
                var response = await GetJobDetailById(partialJob.Id, cancellationToken: cancellationToken);

                if (response.Success)
                {
                    jobs.Add(response.Model);
                }
                else
                {
                    await logger.LiveLogWarningAsync(hubClientService, $"Import: Could not retrieve full job posting details for partial job {partialJob.Id} ({partialJob.Title}) : {response.ErrorMessage} : API Error {response.ErrorModel}");
                }
            }

            await logger.LiveLogInfoAsync(hubClientService, "Import: Finished fetching all jobs from SmartRecruiters...");

            return jobs;
        }

        /// <summary>
        /// Gets ALL the job details
        /// </summary>
        /// <param name="batchSize">The number of jobs to fetch in parallel - this is limited to between 1 and 8. The default is 4 to ensure we don't hit limits.</param>
        /// <returns>A list of the full job details</returns>
        /// <remarks>
        /// This gets all partial job listings recrursively then asynchronously (in parallel) in batches, gets the detail for each one. It's quite intensive, but quick :)
        /// You can also use <see cref="GetAllJobsWithDetails"/> which isn't in parallel, but slower
        /// </remarks>
        public async Task<DataResponse<JobDetail>> GetAllJobsWithDetailsAsync(int batchSize = BatchSize, CancellationToken cancellationToken = default)
        {
            DataResponse<JobDetail> response = new();

            if (batchSize < 1)
            {
                batchSize = 1;
            }

            if (batchSize > MaxBatchSize)
            {
                batchSize = MaxBatchSize;
            }

            await hubClientService.SendInfoAlertAsync($"Import: Started get job details using a batch size of {batchSize}...", cancellationToken);

            var partialJobs = await GetAllJobsList();

            int partialJobCount = partialJobs.Count;

            if (partialJobCount < config.Value.MinExpectedJobs)
            {
                response.Alerts.Add(new AlertModel(AlertType.Danger, $"Import: Warning! Only {partialJobCount} partial jobs were returned from {config.Value.ApiBaseUri}, which is less than the minimum threshold of {config.Value.MinExpectedJobs}! This indicates an API or configuration problem."));
                return response;
            }

            await hubClientService.SendInfoAlertAsync($"Import: About to fetch ALL {partialJobCount} job details from SmartRecruiters using a batchsize of {batchSize}...", cancellationToken);

            var jobs = new List<JobDetail>(partialJobCount);

            var groupedPartialJobs = partialJobs.Chunk(batchSize);

            foreach (var group in groupedPartialJobs)
            {
                var postingTasks = new List<Task>(batchSize);

                foreach (var partialJob in group)
                {
                    postingTasks.Add(GetJobDetailById(partialJob.Id, cancellationToken: cancellationToken));
                }

                await Task.WhenAll(postingTasks);

                foreach (var task in postingTasks)
                {
                    if (task.IsCompleted)
                    {
                        if (task.Status == TaskStatus.RanToCompletion)
                        {
                            var result = ((Task<ResponseWrapper<JobDetail>>)task).Result;

                            if (result.Success)
                            {
                                jobs.Add(result.Model);
                            }
                            else
                            {
                                await hubClientService.SendWarningAlertAsync($"Import: Could not retrieve full job posting details: {result.ErrorMessage} : API Error {result.ErrorModel}", cancellationToken);
                            }
                        }
                        else
                        {
                            if (task.Exception != null)
                            {
                                await logger.LiveLogErrorAsync(hubClientService, $"Import: The task {task.Id} to get a Job Detail failed with status {task.Status}", ex: task.Exception);
                            }
                            else
                            {
                                await logger.LiveLogWarningAsync(hubClientService, $"Import: The task {task.Id} to get a Job Detail failed with status: {task.Status}");
                            }
                        }
                    }

                    double percent = jobs.Count / (double)partialJobCount;

                    if (jobs.Count % 1000 == 0)
                    {
                        await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Import: Fetched {jobs.Count} ({percent:P}) of job details from SmartRecruiters out of {partialJobCount}..."), logger);
                    }
                    else if (jobs.Count % 100 == 0)
                    {
                        await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"Import: Fetched {jobs.Count} ({percent:P}) of job details from SmartRecruiters out of {partialJobCount}..."), null);
                    }
                }
            }

            await logger.LiveLogSuccessAsync(hubClientService, $"Import: Finished fetching all job details from SmartRecruiters. Fetched {jobs.Count} out of {partialJobCount}...");

            response.Data = jobs;
            return response;
        }

        /// <summary>
        /// Gets the full <see cref="JobDetail"/> records for an explicit set of ids, fanned out in
        /// batched-parallel fetches with the same throttling as <see cref="GetAllJobsWithDetailsAsync"/>.
        /// Used by the summary-skip import path to fetch only the jobs whose source <c>updatedOn</c>
        /// timestamp diverges from the persisted <c>SourceUpdatedAt</c>. Returns an empty result without
        /// making any external calls when <paramref name="ids"/> is empty.
        /// </summary>
        /// <param name="ids">The job identifiers to fetch.</param>
        /// <param name="batchSize">Concurrent detail requests per batch (clamped to 1–8 like the full-fetch path).</param>
        public async Task<DataResponse<JobDetail>> GetJobsByIdsAsync(IReadOnlyCollection<string> ids, int batchSize = BatchSize, CancellationToken cancellationToken = default)
        {
            var response = new DataResponse<JobDetail>();

            if (ids is null || ids.Count == 0)
            {
                response.Data = [];
                return response;
            }

            if (batchSize < 1)
            {
                batchSize = 1;
            }

            if (batchSize > MaxBatchSize)
            {
                batchSize = MaxBatchSize;
            }

            // Deduplicate while preserving order so progress reporting and any caller-side ordering stays stable.
            var unique = new List<string>(ids.Count);
            var seen = new HashSet<string>(ids.Count, StringComparer.Ordinal);
            foreach (var id in ids)
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }

                if (seen.Add(id))
                {
                    unique.Add(id);
                }
            }

            if (unique.Count == 0)
            {
                response.Data = [];
                return response;
            }

            await hubClientService.SendInfoAlertAsync($"Import: About to fetch {unique.Count} targeted job details from SmartRecruiters using a batchsize of {batchSize}...", cancellationToken);

            var jobs = new List<JobDetail>(unique.Count);
            var groupedIds = unique.Chunk(batchSize);

            foreach (var group in groupedIds)
            {
                var postingTasks = new List<Task<ResponseWrapper<JobDetail>>>(batchSize);

                foreach (var id in group)
                {
                    postingTasks.Add(GetJobDetailById(id, cancellationToken: cancellationToken));
                }

                await Task.WhenAll(postingTasks);

                foreach (var task in postingTasks)
                {
                    if (task.Status == TaskStatus.RanToCompletion)
                    {
                        var result = task.Result;

                        if (result.Success)
                        {
                            jobs.Add(result.Model);
                        }
                        else
                        {
                            await hubClientService.SendWarningAlertAsync($"Import: Could not retrieve full job posting details: {result.ErrorMessage} : API Error {result.ErrorModel}", cancellationToken);
                        }
                    }
                    else if (task.Exception != null)
                    {
                        await logger.LiveLogErrorAsync(hubClientService, $"Import: The task {task.Id} to get a targeted Job Detail failed with status {task.Status}", ex: task.Exception);
                    }
                    else
                    {
                        await logger.LiveLogWarningAsync(hubClientService, $"Import: The task {task.Id} to get a targeted Job Detail failed with status: {task.Status}");
                    }
                }
            }

            await logger.LiveLogSuccessAsync(hubClientService, $"Import: Finished targeted detail fetch from SmartRecruiters. Fetched {jobs.Count} out of {unique.Count}...");

            response.Data = jobs;
            return response;
        }

        /// <summary>
        /// Gets all job details, grouped by reference, so jobs in same language should be grouped together. Not currently used.
        /// </summary>
        /// <returns>Jobs grouped by reference. Each job should be a distinct language.</returns>
        public async Task<DataResponse<JobDetailGrouped>> GetAllJobsWithDetailsGrouped(CancellationToken cancellationToken = default)
        {
            DataResponse<JobDetailGrouped> response = new();

            var jobsResponse = await GetAllJobsWithDetailsAsync(cancellationToken: cancellationToken); // if there are issues with rate limiting, change this to GetAllJobsWithDetails()

            if (jobsResponse.HasData)
            {
                var jobsGrouped = jobsResponse.Data.GroupBy(x => x.RefNumber).ToList();

                var postings = new List<JobDetailGrouped>(jobsGrouped.Count);

                foreach (var group in jobsGrouped)
                {
                    postings.Add(new JobDetailGrouped()
                    {
                        Reference = group.Key,
                        Jobs = group
                    });
                }

                response.Data = postings;
            }

            return response;
        }

        private async Task AddJobsRecursive(List<Content> jobs, int limit, string? pageId, int iteration = 0)
        {
            var response = await GetJobsList(limit, pageId);

            if (response.Success)
            {
                jobs.AddRange(response.Model.Content);

                logger.LogDebug("Import: Fetched {cnt} jobs recursively from SmartRecruiters on iteration {iteration}...", response.Model.Content.Count, iteration);

                await hubClientService.SendInfoAlertAsync($"Import: Fetched {response.Model.Content.Count} jobs list recursively from SmartRecruiters on iteration {iteration}..");

                if (jobs.Count < response.Model.TotalFound && !string.IsNullOrEmpty(response.Model.NextPageId))
                {
                    if (++iteration < config.Value.MaxIterations)
                    {
                        await AddJobsRecursive(jobs, limit, response.Model.NextPageId, iteration);
                    }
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
            var response = await GetJobDetailById(id, includeJson: true, cancellationToken: cancellationToken);

            return response.Json ?? string.Empty;
        }

        /// <summary>
        /// The API endpoint
        /// </summary>
        public string EndpointUrl => config.Value.ApiBaseUri.ToString();

        /// <summary>
        /// The API Key or client Id
        /// </summary>
        public string Username => !string.IsNullOrEmpty(config.Value.ApiKey) ? config.Value.ApiKey.ToString() : config.Value.ClientId;

        public bool SupportsJobSearch => true;

        /// <summary>
        /// Gets the configuration JSON
        /// </summary>
        /// <returns></returns>
        public string GetConfigJson() => JsonSerializer.Serialize(config.Value);

        public async Task<DataResponse<AtsJob>> SearchJobsAsync(string? id, string? reference, string? keyword, CancellationToken ct)
        {
            DataResponse<AtsJob> response = new();

            if (!string.IsNullOrEmpty(id))
            {
                var jobResponse = await restClient.Get<JobDetail>($"jobs/{id}", cancellationToken: ct);

                if (jobResponse.Success)
                {
                    response.Data = jobResponse.Model.AsEnumerableOfOne().Select(j => 
                    new AtsJob()
                    { 
                        Id = j.Id,
                        Reference = j.RefNumber,
                        Title = j.Title,
                        Created = j.CreatedOn,
                        Updated = j.UpdatedOn,
                        Status = j.Status,
                        Visibility = j.PostingStatus,
                        Location = $"{j.Location?.City} {j.Location?.Country}",
                    }).ToList();
                }
                else
                {
                    response.Alerts.Add(new AlertModel(AlertType.Warning, jobResponse.ErrorMessage ?? jobResponse.ErrorModel?.Message ?? $"No job found with id of {id}"));
                }

                return response;
            }

            if (!string.IsNullOrEmpty(reference))
            {
                keyword = reference;
                reference = null;
            }

            var qs = new Dictionary<string, StringValues>()
            {
                { "q", keyword },
                { "limit", "100" }
            };

            var jobsearch = await restClient.Get<JobsResponse>($"jobs", qs, cancellationToken: ct);

            if (jobsearch.Success)
            {
                response.Data = jobsearch.Model.Content.Select(j => new AtsJob()
                {
                    Id = j.Id,
                    Reference = j.RefNumber,
                    Title = j.Title,
                    Created = j.CreatedOn,
                    Updated = j.UpdatedOn,
                    Status = j.Status,
                    Visibility = j.PostingStatus,
                    Location = $"{j.Location?.City} {j.Location?.Country}",
                }).ToList();
            }
            else
            {
                response.Alerts.Add(new AlertModel(AlertType.Warning, $"No jobs found with title containing '{keyword}'"));
            }

            return response;
        }
    }
}
