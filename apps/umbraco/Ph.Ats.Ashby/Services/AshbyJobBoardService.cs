using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Ashby.HttpRest;
using Ph.Ats.Ashby.Models;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Rest;
using Ph.SignalR.Hubs;

namespace Ph.Ats.Ashby.Services
{
    /// <summary>
    /// Service that retrieves jobs from the Ashby ATS API and submits applications.
    /// </summary>
    public sealed class AshbyJobBoardService : IJobJsonService, IAtsConfigService, IRawAtsResponseService, IAshbyJobBoardService
    {
        private readonly AshbyRestClient restClient;
        private readonly IOptions<AshbyConfig> config;
        private readonly ILogger<AshbyJobBoardService> logger;
        private readonly IImportHubClientService hubClientService;
        private readonly SemaphoreSlim detailFetchSemaphore;

        public AshbyJobBoardService(AshbyRestClient restClient, IOptions<AshbyConfig> config, ILogger<AshbyJobBoardService> logger, IImportHubClientService hubClientService)
        {
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.config = config;
            this.logger = logger;
            this.hubClientService = hubClientService;
            var maxConcurrent = Math.Max(1, config.Value.MaxConcurrentRequests);
            detailFetchSemaphore = new SemaphoreSlim(maxConcurrent, maxConcurrent);
        }

        /// <summary>
        /// Gets all job postings from <c>jobPosting.list</c>.
        /// </summary>
        public async Task<ResponseWrapper<List<AshbyJobPosting>>> GetJobPostingsList(bool listed = true, CancellationToken cancellationToken = default)
        {
            await hubClientService.SendInfoAlertAsync($"About to fetch postings list from Ashby using {StringHelper.RedactString(config.Value.ApiKey)}", cancellationToken);

            var body = new { listedOnly = listed };

            var response = await restClient.Post<AshbyResponse<List<AshbyJobPosting>>>("jobPosting.list", body, queryParameters: null, includeJson: false, cancellationToken);

            var wrapper = AshbyEnvelope.Unwrap(response, results => results ?? []);

            if (wrapper.Success && wrapper.HasModel)
            {
                await hubClientService.SendSuccessAlertAsync($"Fetched {wrapper.Model?.Count} postings", cancellationToken);
            }
            else
            {
                await hubClientService.SendErrorAlertAsync($"{wrapper.ErrorMessage}", cancellationToken: cancellationToken);
            }

            return wrapper;
        }

        /// <summary>
        /// Gets all listed postings via <see cref="GetJobPostingsList"/> then fans out <see cref="GetJob"/>
        /// calls in parallel, capped by <see cref="AshbyConfig.MaxConcurrentRequests"/>.
        /// </summary>
        public async Task<ResponseWrapper<List<AshbyJob>>> GetAllJobs(bool listed = true, CancellationToken cancellationToken = default)
        {
            try
            {
                return await GetAllJobsCore(listed, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Best-effort terminal alert; suppress secondary failures so the cancel signal still surfaces to the caller.
                try { await hubClientService.SendErrorAlertAsync("Ashby job import was cancelled.", cancellationToken: CancellationToken.None); } catch { }
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled exception in AshbyJobBoardService.GetAllJobs");
                try { await hubClientService.SendErrorAlertAsync($"Ashby job import failed unexpectedly: {ex.Message}", ex, cancellationToken: CancellationToken.None); } catch { }
                return new ResponseWrapper<List<AshbyJob>>
                {
                    Success = false,
                    StatusCode = HttpStatusCode.InternalServerError,
                    ErrorMessage = ex.Message,
                    Model = [],
                };
            }
        }

        private async Task<ResponseWrapper<List<AshbyJob>>> GetAllJobsCore(bool listed, CancellationToken cancellationToken)
        {
            var listResponse = await GetJobPostingsList(listed, cancellationToken);

            if (!listResponse.Success || listResponse.Model is null)
            {
                return new ResponseWrapper<List<AshbyJob>>
                {
                    Success = false,
                    StatusCode = listResponse.StatusCode,
                    StatusReason = listResponse.StatusReason,
                    ErrorMessage = listResponse.ErrorMessage ?? "Failed to fetch Ashby job postings list.",
                    RequestUrl = listResponse.RequestUrl,
                    Model = [],
                };
            }

            var postings = listResponse.Model;

            if (postings.Count == 0)
            {
                await hubClientService.SendInfoAlertAsync("No listed Ashby postings to import.", cancellationToken);
                return new ResponseWrapper<List<AshbyJob>>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = [],
                };
            }

            if (config.Value.MaxJobsToFetch is int cap && cap > 0)
            {
                if (postings.Count > cap)
                {
                    await hubClientService.SendWarningAlertAsync($"⚠ MaxJobsToFetch is set to {cap} (testing mode) — capping to first {cap} of {postings.Count} postings. Unset this in config for a full import.", cancellationToken: cancellationToken);
                    postings = postings.Take(cap).ToList();
                }
                else
                {
                    await hubClientService.SendInfoAlertAsync($"⚠ MaxJobsToFetch is set to {cap} (testing mode). Posting count ({postings.Count}) is within the cap so all postings will be fetched, but unset this in config for production.", cancellationToken: cancellationToken);
                }
            }

            return await FetchJobDetailsForAsync(postings.Select(p => p.Id).ToList(), cancellationToken);
        }

        /// <summary>
        /// Fans out <c>jobPosting.info</c> calls for the supplied identifiers, resolves locations against a single
        /// <c>location.list</c> response, and returns the assembled <see cref="AshbyJob"/> list. Returns an empty
        /// list without making any external calls when <paramref name="ids"/> is empty.
        /// </summary>
        public async Task<ResponseWrapper<List<AshbyJob>>> GetJobsByIdsAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default)
        {
            if (ids is null || ids.Count == 0)
            {
                return new ResponseWrapper<List<AshbyJob>>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = [],
                };
            }

            // De-duplicate while preserving order so progress reporting and any caller-side ordering stays stable.
            var unique = new List<string>(ids.Count);
            var seen = new HashSet<string>(ids.Count, StringComparer.Ordinal);
            foreach (var id in ids)
            {
                if (string.IsNullOrWhiteSpace(id)) continue;
                if (seen.Add(id)) unique.Add(id);
            }

            return await FetchJobDetailsForAsync(unique, cancellationToken);
        }

        private async Task<ResponseWrapper<List<AshbyJob>>> FetchJobDetailsForAsync(List<string> ids, CancellationToken cancellationToken)
        {
            if (ids.Count == 0)
            {
                return new ResponseWrapper<List<AshbyJob>>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = [],
                };
            }

            await hubClientService.SendInfoAlertAsync($"About to fetch details for {ids.Count} jobs from Ashby (max {Math.Max(1, config.Value.MaxConcurrentRequests)} concurrent)...", cancellationToken);

            // Report progress at roughly every 10% — at least every job for tiny sets, capped so big sets don't spam.
            var progressStep = Math.Clamp(ids.Count / 10, 1, 25);
            var completed = 0;
            var lastReported = 0;
            var progressLock = new object();

            async Task<ResponseWrapper<AshbyJob>> FetchWithProgress(string id)
            {
                var result = await FetchJobThrottledAsync(id, cancellationToken);
                var done = Interlocked.Increment(ref completed);

                bool shouldReport = false;
                lock (progressLock)
                {
                    if (done == ids.Count || done - lastReported >= progressStep)
                    {
                        lastReported = done;
                        shouldReport = true;
                    }
                }

                if (shouldReport)
                {
                    var percent = (int)Math.Round(done * 100.0 / ids.Count);
                    await hubClientService.SendInfoAlertAsync($"Fetched {done}/{ids.Count} ({percent}%) job details from Ashby...", cancellationToken);
                }

                return result;
            }

            var detailTask = Task.WhenAll(ids.Select(FetchWithProgress));
            // Include archived + hierarchy so jobs referencing closed offices or region nodes still resolve.
            var locationsTask = GetAllLocations(includeArchived: true, includeLocationHierarchy: true, cancellationToken: cancellationToken);

            await Task.WhenAll(detailTask, locationsTask);

            var detailResponses = detailTask.Result;
            var locationsResponse = locationsTask.Result;

            if (!locationsResponse.Success || locationsResponse.Model is null)
            {
                await hubClientService.SendErrorAlertAsync($"Failed to fetch Ashby locations — jobs will be imported without resolved locations. {locationsResponse.ErrorMessage}", cancellationToken: cancellationToken);
            }

            var locationLookup = BuildLocationLookup(locationsResponse);

            var jobs = new List<AshbyJob>(detailResponses.Length);
            int failureCount = 0;

            foreach (var detail in detailResponses)
            {
                if (detail.Success && detail.Model is not null)
                {
                    detail.Model.Locations = ResolveLocations(detail.Model, locationLookup);
                    jobs.Add(detail.Model);
                }
                else
                {
                    failureCount++;
                    logger.LogWarning("Failed to fetch Ashby job posting detail (status {StatusCode}): {Error}", detail.StatusCode, detail.ErrorMessage);
                }
            }

            var allFailed = failureCount == detailResponses.Length;

            if (allFailed)
            {
                await hubClientService.SendErrorAlertAsync($"All {detailResponses.Length} Ashby job detail requests failed.", cancellationToken: cancellationToken);
            }
            else if (failureCount > 0)
            {
                await hubClientService.SendInfoAlertAsync($"Fetched {jobs.Count}/{detailResponses.Length} Ashby jobs ({failureCount} failed — see logs).", cancellationToken);
            }
            else
            {
                await hubClientService.SendSuccessAlertAsync($"Fetched all {jobs.Count} Ashby jobs successfully.", cancellationToken);
            }

            return new ResponseWrapper<List<AshbyJob>>
            {
                Success = !allFailed,
                StatusCode = allFailed ? HttpStatusCode.BadGateway : HttpStatusCode.OK,
                Model = jobs,
                ErrorMessage = allFailed
                    ? $"All {detailResponses.Length} Ashby jobPosting.info requests failed."
                    : null,
            };
        }

        /// <summary>
        /// Builds an id→<see cref="AshbyLocation"/> dictionary for the duration of a single
        /// <see cref="GetAllJobs"/> call. Returns an empty dictionary (and warns) if the
        /// locations call failed, so jobs still flow without resolved locations.
        /// </summary>
        private Dictionary<string, AshbyLocation> BuildLocationLookup(ResponseWrapper<List<AshbyLocation>> locationsResponse)
        {
            if (!locationsResponse.Success || locationsResponse.Model is null)
            {
                logger.LogWarning("Failed to fetch Ashby locations (status {StatusCode}): {Error}. Jobs will be returned without resolved locations.", locationsResponse.StatusCode, locationsResponse.ErrorMessage);
                return [];
            }

            var lookup = new Dictionary<string, AshbyLocation>(locationsResponse.Model.Count, StringComparer.Ordinal);

            foreach (var location in locationsResponse.Model)
            {
                lookup[location.Id] = location;
            }

            return lookup;
        }

        /// <summary>
        /// Resolves a job's <see cref="AshbyJob.LocationIds"/> against <paramref name="lookup"/>,
        /// preserving order (primary first, then secondaries) and de-duping.
        /// </summary>
        private List<AshbyLocation> ResolveLocations(AshbyJob job, IReadOnlyDictionary<string, AshbyLocation> lookup)
        {
            if (lookup.Count == 0 || job.LocationIds is null)
            {
                return [];
            }

            var resolved = new List<AshbyLocation>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var missing = new List<string>();

            void TryAdd(string? id)
            {
                if (string.IsNullOrEmpty(id) || !seen.Add(id))
                {
                    return;
                }
                if (lookup.TryGetValue(id, out var loc))
                {
                    resolved.Add(loc);
                }
                else
                {
                    missing.Add(id);
                }
            }

            TryAdd(job.LocationIds.PrimaryLocationId);

            if (job.LocationIds.SecondaryLocationIds is { } secondaries)
            {
                foreach (var id in secondaries)
                {
                    TryAdd(id);
                }
            }

            if (missing.Count > 0)
            {
                logger.LogWarning("Ashby job {JobId} references {Count} unknown location id(s): {MissingIds}", job.Id, missing.Count, string.Join(", ", missing));
            }

            return resolved;
        }

        /// <summary>
        /// Gets the details for a single Ashby job from <c>jobPosting.info</c>.
        /// </summary>
        public Task<ResponseWrapper<AshbyJob>> GetJob(string id, CancellationToken cancellationToken = default) =>
            GetJobInternal(id, includeJson: false, cancellationToken);

        /// <summary>
        /// Retrieves information about the configured Ashby API key from <c>apiKey.info</c>.
        /// </summary>
        public async Task<ResponseWrapper<JsonElement>> GetApiKeyInfo(CancellationToken cancellationToken = default)
        {
            var response = await restClient.Post<AshbyResponse<JsonElement>>(
                "apiKey.info", new { }, queryParameters: null, includeJson: false, cancellationToken);

            return AshbyEnvelope.Unwrap(response, results => results);
        }

        private async Task<ResponseWrapper<AshbyJob>> GetJobInternal(string id, bool includeJson, CancellationToken cancellationToken)
        {
            var body = new { jobPostingId = id };

            var response = await restClient.Post<AshbyResponse<AshbyJob>>(
                "jobPosting.info", body, queryParameters: null, includeJson: includeJson, cancellationToken);

            return AshbyEnvelope.Unwrap<AshbyJob, AshbyJob>(response, results => results!);
        }

        /// <summary>
        /// Gets the raw JSON for a single Ashby job posting (used for diagnostics).
        /// </summary>
        public async Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default)
        {
            var wrapper = await GetJobInternal(id, includeJson: true, cancellationToken);
            return wrapper.Json ?? string.Empty;
        }

        /// <summary>
        /// Gets all locations from <c>location.list</c>, following Ashby's cursor-based pagination
        /// until <c>moreDataAvailable</c> is false.
        /// </summary>
        public async Task<ResponseWrapper<List<AshbyLocation>>> GetAllLocations(bool includeArchived = false, bool includeLocationHierarchy = false, string? syncToken = null, CancellationToken cancellationToken = default)
        {
            await hubClientService.SendInfoAlertAsync($"About to fetch all locations from Ashby...", cancellationToken);

            var aggregated = new List<AshbyLocation>();
            string? cursor = null;
            ResponseWrapper<AshbyResponse<List<AshbyLocation>>>? lastResponse = null;

            // Hard upper bound on page count to avoid an infinite loop if the API misbehaves.
            // 100 results/page * 1000 pages = 100,000 locations — far above any realistic tenant.
            const int maxPages = 1000;

            for (int page = 0; page < maxPages; page++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var body = new Dictionary<string, object?>
                {
                    ["includeArchived"] = includeArchived,
                    ["includeLocationHierarchy"] = includeLocationHierarchy,
                };

                if (!string.IsNullOrEmpty(cursor))
                {
                    body["cursor"] = cursor;
                }

                if (!string.IsNullOrEmpty(syncToken))
                {
                    body["syncToken"] = syncToken;
                }

                lastResponse = await restClient.Post<AshbyResponse<List<AshbyLocation>>>(
                    "location.list", body, queryParameters: null, includeJson: false, cancellationToken);

                if (!lastResponse.Success || lastResponse.Model is null || !lastResponse.Model.Success)
                {
                    return AshbyEnvelope.Unwrap(lastResponse, results => results ?? []);
                }

                if (lastResponse.Model.Results is { Count: > 0 } pageResults)
                {
                    aggregated.AddRange(pageResults);
                }

                if (lastResponse.Model.MoreDataAvailable != true || string.IsNullOrEmpty(lastResponse.Model.NextCursor))
                {
                    break;
                }

                cursor = lastResponse.Model.NextCursor;

                // Only chatter about pagination from page 2 onward — single-page fetches don't need a progress alert.
                if (page >= 1)
                {
                    await hubClientService.SendInfoAlertAsync($"Fetched location page {page + 1}, fetching next...", cancellationToken);
                }
            }

            await hubClientService.SendSuccessAlertAsync($"Fetched {aggregated.Count} Ashby locations.", cancellationToken);

            return new ResponseWrapper<List<AshbyLocation>>
            {
                Success = true,
                StatusCode = lastResponse?.StatusCode ?? HttpStatusCode.OK,
                StatusReason = lastResponse?.StatusReason,
                RequestUrl = lastResponse?.RequestUrl,
                Token = lastResponse?.Token,
                Model = aggregated,
            };
        }

        public string GetConfigJson() => JsonSerializer.Serialize(config.Value);

        public bool SupportsJobJson => true;

        public string EndpointUrl => config.Value.ApiBaseUri.ToString();

        public string Username => config.Value.ServiceName;

        public bool SupportsRawResponse => false;

        public Task<IActionResult> GetRawAtsResponse(CancellationToken cancellationToken)
        {
            throw new NotImplementedException("AshbyJobBoardService.GetRawAtsResponse is not yet implemented.");
        }

        public bool SupportsJobSearch => false;

        public Task<DataResponse<AtsJob>> SearchJobsAsync(string? id, string? reference, string? keyword, CancellationToken ct)
        {
            var response = new DataResponse<AtsJob>();
            response.Alerts.Add(new AlertModel(AlertType.Warning, "Ashby job search is not yet implemented."));
            return Task.FromResult(response);
        }

        private async Task<ResponseWrapper<AshbyJob>> FetchJobThrottledAsync(string id, CancellationToken cancellationToken)
        {
            await detailFetchSemaphore.WaitAsync(cancellationToken);
            try
            {
                return await GetJob(id, cancellationToken);
            }
            finally
            {
                detailFetchSemaphore.Release();
            }
        }

    }
}
