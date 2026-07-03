using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Icims.HttpRest;
using Ph.Ats.Icims.Models;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Rest;
using Ph.SignalR.Hubs;

namespace Ph.Ats.Icims.Services
{
    /// <summary>
    /// iCIMS API client.
    /// </summary>
    /// <remarks>
    /// Fetching all published jobs is a two-pass operation:
    /// <list type="number">
    ///   <item><c>GET /search/portals/{Portal}</c> returns a lightweight <see cref="IcimsJobSearchResult"/> list.</item>
    ///   <item>For each result, <c>GET /jobs/{id}?fields=...</c> returns the full <see cref="IcimsJob"/>.</item>
    /// </list>
    /// Detail calls fan out in parallel, capped by <see cref="IcimsConfig.MaxConcurrentRequests"/>.
    /// Mirrors the pattern used by <c>Ph.Ats.Ashby.Services.AshbyJobBoardService</c>.
    /// </remarks>
    public sealed class IcimsJobBoardService : IIcimsJobBoardService, IJobJsonService, IAtsConfigService, IRawAtsResponseService
    {
        private readonly IcimsRestClient restClient;
        private readonly IOptions<IcimsConfig> config;
        private readonly ILogger<IcimsJobBoardService> logger;
        private readonly IImportHubClientService hubClientService;
        private readonly SemaphoreSlim detailFetchSemaphore;
        private readonly ConcurrentDictionary<(long CompanyId, long AddressId), Task<IcimsAddress?>> addressCache = new();

        public IcimsJobBoardService(IcimsRestClient restClient, IOptions<IcimsConfig> config, ILogger<IcimsJobBoardService> logger, IImportHubClientService hubClientService)
        {
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            var maxConcurrent = Math.Max(1, config.Value.MaxConcurrentRequests);
            detailFetchSemaphore = new SemaphoreSlim(maxConcurrent, maxConcurrent);
        }

        // --- IIcimsJobBoardService ------------------------------------------

        /// <inheritdoc />
        public async Task<ResponseWrapper<List<IcimsJobSearchResult>>> GetJobSearchResults(CancellationToken cancellationToken = default)
        {
            var portal = string.IsNullOrWhiteSpace(config.Value.Portal) ? "Careers" : config.Value.Portal;
            var path = $"search/portals/{Uri.EscapeDataString(portal)}";

            await hubClientService.SendInfoAlertAsync($"Fetching iCIMS job list for portal '{portal}'...", cancellationToken);

            var response = await restClient.Get<IcimsJobSearchResponse>(path, includeJson: false, cancellationToken: cancellationToken);

            var wrapper = new ResponseWrapper<List<IcimsJobSearchResult>>
            {
                Json = response.Json,
                JsonRequested = response.JsonRequested,
                Token = response.Token,
                RequestUrl = response.RequestUrl,
                StatusCode = response.StatusCode,
                StatusReason = response.StatusReason,
                ErrorModel = response.ErrorModel,
                ErrorMessage = response.ErrorMessage,
                Success = response.Success,
                Model = response.Model?.SearchResults ?? [],
            };

            if (wrapper.Success)
            {
                await hubClientService.SendSuccessAlertAsync($"iCIMS portal returned {wrapper.Model?.Count ?? 0} job(s).", cancellationToken);
            }
            else
            {
                await hubClientService.SendErrorAlertAsync($"iCIMS portal search failed: {wrapper.ErrorMessage}", cancellationToken: cancellationToken);
            }

            return wrapper;
        }

        /// <inheritdoc />
        public async Task<ResponseWrapper<List<IcimsJob>>> GetAllJobs(CancellationToken cancellationToken = default)
        {
            try
            {
                return await GetAllJobsCore(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                try { await hubClientService.SendErrorAlertAsync("iCIMS job import was cancelled.", cancellationToken: CancellationToken.None); } catch { }
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled exception in IcimsJobBoardService.GetAllJobs");
                try { await hubClientService.SendErrorAlertAsync($"iCIMS job import failed unexpectedly: {ex.Message}", ex, cancellationToken: CancellationToken.None); } catch { }
                return new ResponseWrapper<List<IcimsJob>>
                {
                    Success = false,
                    StatusCode = HttpStatusCode.InternalServerError,
                    ErrorMessage = ex.Message,
                    Model = [],
                };
            }
        }

        private async Task<ResponseWrapper<List<IcimsJob>>> GetAllJobsCore(CancellationToken cancellationToken)
        {
            var listResponse = await GetJobSearchResults(cancellationToken);

            if (!listResponse.Success || listResponse.Model is null)
            {
                return new ResponseWrapper<List<IcimsJob>>
                {
                    Success = false,
                    StatusCode = listResponse.StatusCode,
                    StatusReason = listResponse.StatusReason,
                    ErrorMessage = listResponse.ErrorMessage ?? "Failed to fetch iCIMS job search list.",
                    RequestUrl = listResponse.RequestUrl,
                    Model = [],
                };
            }

            var results = listResponse.Model;

            if (results.Count == 0)
            {
                await hubClientService.SendInfoAlertAsync("No published iCIMS jobs to import.", cancellationToken);
                return new ResponseWrapper<List<IcimsJob>>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = [],
                };
            }

            if (config.Value.MaxJobsToFetch is int cap && cap > 0)
            {
                if (results.Count > cap)
                {
                    await hubClientService.SendWarningAlertAsync($"⚠ MaxJobsToFetch is set to {cap} (testing mode) — capping to first {cap} of {results.Count} iCIMS jobs. Unset this in config for a full import.", cancellationToken: cancellationToken);
                    results = results.Take(cap).ToList();
                }
                else
                {
                    await hubClientService.SendInfoAlertAsync($"⚠ MaxJobsToFetch is set to {cap} (testing mode). Job count ({results.Count}) is within the cap so all jobs will be fetched, but unset this in config for production.", cancellationToken: cancellationToken);
                }
            }

            return await FetchJobDetailsForAsync(results, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<ResponseWrapper<List<IcimsJob>>> GetJobsByIdsAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default)
        {
            if (ids is null || ids.Count == 0)
            {
                return new ResponseWrapper<List<IcimsJob>>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = [],
                };
            }

            var results = new List<IcimsJobSearchResult>(ids.Count);
            var seen = new HashSet<string>(ids.Count, StringComparer.Ordinal);

            foreach (var id in ids)
            {
                if (string.IsNullOrWhiteSpace(id) || !seen.Add(id))
                {
                    continue;
                }

                if (long.TryParse(id, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                {
                    results.Add(new IcimsJobSearchResult { Id = parsed });
                }
                else
                {
                    logger.LogWarning("Skipping invalid iCIMS job id '{JobId}' in targeted detail fetch.", id);
                }
            }

            return await FetchJobDetailsForAsync(results, cancellationToken);
        }

        private async Task<ResponseWrapper<List<IcimsJob>>> FetchJobDetailsForAsync(List<IcimsJobSearchResult> results, CancellationToken cancellationToken)
        {
            if (results.Count == 0)
            {
                return new ResponseWrapper<List<IcimsJob>>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = [],
                };
            }

            await hubClientService.SendInfoAlertAsync($"About to fetch details for {results.Count} iCIMS jobs (max {Math.Max(1, config.Value.MaxConcurrentRequests)} concurrent)...", cancellationToken);

            var progressStep = Math.Clamp(results.Count / 10, 1, 25);
            var completed = 0;
            var lastReported = 0;
            var progressLock = new object();

            async Task<(IcimsJobSearchResult Summary, ResponseWrapper<IcimsJob> Detail)> FetchWithProgress(IcimsJobSearchResult summary)
            {
                var detail = await FetchJobThrottledAsync(summary.Id.ToString(), cancellationToken);
                var done = Interlocked.Increment(ref completed);

                bool shouldReport;
                lock (progressLock)
                {
                    shouldReport = done == results.Count || done - lastReported >= progressStep;
                    if (shouldReport)
                    {
                        lastReported = done;
                    }
                }

                if (shouldReport)
                {
                    var percent = (int)Math.Round(done * 100.0 / results.Count);
                    await hubClientService.SendInfoAlertAsync($"Fetched {done}/{results.Count} ({percent}%) iCIMS job details...", cancellationToken);
                }

                return (summary, detail);
            }

            var detailPairs = await Task.WhenAll(results.Select(FetchWithProgress));

            await ResolveLocationAddressesAsync(detailPairs.Select(p => p.Detail.Model).Where(j => j is not null)!, cancellationToken);

            var jobs = new List<IcimsJob>(detailPairs.Length);
            int failureCount = 0;

            foreach (var (summary, detail) in detailPairs)
            {
                if (detail.Success && detail.Model is not null)
                {
                    // The detail endpoint doesn't return the portal URL — carry it across from the search result.
                    detail.Model.PortalUrl = summary.PortalUrl;
                    if (detail.Model.Id == 0)
                    {
                        detail.Model.Id = summary.Id;
                    }
                    jobs.Add(detail.Model);
                }
                else
                {
                    failureCount++;
                    logger.LogWarning("Failed to fetch iCIMS job {JobId} detail (status {StatusCode}): {Error}", summary.Id, detail.StatusCode, detail.ErrorMessage);
                }
            }

            var allFailed = failureCount == detailPairs.Length;

            if (allFailed)
            {
                await hubClientService.SendErrorAlertAsync($"All {detailPairs.Length} iCIMS job detail requests failed.", cancellationToken: cancellationToken);
            }
            else if (failureCount > 0)
            {
                await hubClientService.SendInfoAlertAsync($"Fetched {jobs.Count}/{detailPairs.Length} iCIMS jobs ({failureCount} failed — see logs).", cancellationToken);
            }
            else
            {
                await hubClientService.SendSuccessAlertAsync($"Fetched all {jobs.Count} iCIMS jobs successfully.", cancellationToken);
            }

            return new ResponseWrapper<List<IcimsJob>>
            {
                Success = !allFailed,
                StatusCode = allFailed ? HttpStatusCode.BadGateway : HttpStatusCode.OK,
                Model = jobs,
                ErrorMessage = allFailed
                    ? $"All {detailPairs.Length} iCIMS job detail requests failed."
                    : null,
            };
        }

        /// <inheritdoc />
        public Task<ResponseWrapper<IcimsJob>> GetJob(string id, CancellationToken cancellationToken = default) =>
            GetJobInternal(id, includeJson: false, cancellationToken);

        private async Task<ResponseWrapper<IcimsJob>> GetJobInternal(string id, bool includeJson, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);

            var path = $"jobs/{Uri.EscapeDataString(id)}?fields={Uri.EscapeDataString(config.Value.JobDetailFields)}";
            var response = await restClient.Get<IcimsJob>(path, includeJson: includeJson, cancellationToken: cancellationToken);

            // iCIMS' /jobs/{id} detail endpoint doesn't include the id field in the response body —
            // it's implicit in the URL. Patch it from the requested id so callers see a populated
            // `Id` / `Identifier` regardless of which fetch path they came in via. The bulk fetch in
            // GetAllJobs also runs this fix-up against the summary row; this handles the single-job
            // path (used by Easy Apply's form source and any future ad-hoc lookup).
            if (response.Success && response.Model is { Id: 0 } job
                && long.TryParse(id, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsedId))
            {
                job.Id = parsedId;
            }

            // Resolve tenant-specific job-family taxonomy fields from the JSON extension data.
            // Sandbox and production iCIMS tenants use different field ids for these properties;
            // IcimsFieldMap holds the per-tenant ids and is configured per environment.
            if (response.Success && response.Model is { } resolvedJob)
            {
                ResolveTenantFieldMap(resolvedJob);
            }

            return response;
        }

        private async Task<ResponseWrapper<IcimsJob>> FetchJobThrottledAsync(string id, CancellationToken cancellationToken)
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

        /// <inheritdoc />
        public Task<IcimsAddress?> GetAddressAsync(long companyId, long addressId, CancellationToken cancellationToken = default)
        {
            if (companyId <= 0 || addressId <= 0)
            {
                return Task.FromResult<IcimsAddress?>(null);
            }

            return addressCache.GetOrAdd((companyId, addressId), key => FetchAddressAsync(key.CompanyId, key.AddressId, cancellationToken));
        }

        private async Task<IcimsAddress?> FetchAddressAsync(long companyId, long addressId, CancellationToken cancellationToken)
        {
            var path = $"companies/{companyId}/fields/addresses/{addressId}";
            var response = await restClient.Get<IcimsAddress>(path, includeJson: false, cancellationToken: cancellationToken);

            if (!response.Success || response.Model is null)
            {
                logger.LogWarning("iCIMS address lookup failed for company {CompanyId}, address {AddressId} (status {StatusCode}): {Error}",
                    companyId, addressId, response.StatusCode, response.ErrorMessage);
                return null;
            }

            return response.Model;
        }

        /// <summary>
        /// Copies the tenant-specific job-family taxonomy values from <see cref="IcimsJob.ExtraFields"/>
        /// onto the strongly-typed <see cref="IcimsJob.JobCategory"/> / <see cref="IcimsJob.JobFamily"/> /
        /// <see cref="IcimsJob.SubJobFamily"/> properties. The source field ids come from
        /// <see cref="IcimsConfig.FieldMap"/>, which differs between sandbox and production iCIMS tenants.
        /// </summary>
        private void ResolveTenantFieldMap(IcimsJob job)
        {
            if (job.ExtraFields is not { Count: > 0 } extras)
            {
                return;
            }

            var fieldMap = config.Value.FieldMap;

            job.JobCategory = ReadStringField(extras, fieldMap.JobCategory) ?? job.JobCategory;
            job.JobFamily = ReadStringField(extras, fieldMap.JobFamily) ?? job.JobFamily;
            job.SubJobFamily = ReadStringField(extras, fieldMap.SubJobFamily) ?? job.SubJobFamily;
        }

        private static string? ReadStringField(IReadOnlyDictionary<string, JsonElement> extras, string? fieldId)
        {
            if (string.IsNullOrWhiteSpace(fieldId) || !extras.TryGetValue(fieldId, out var element))
            {
                return null;
            }

            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Null => null,
                JsonValueKind.Undefined => null,
                // Some iCIMS tenants surface taxonomy values as listnodes ({ id, value }); fall back
                // to the value property so we still get a usable string.
                JsonValueKind.Object when element.TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.String => v.GetString(),
                _ => null,
            };
        }

        /// <summary>
        /// For every job's primary + additional locations, fans out cached
        /// <c>GET /companies/{companyId}/fields/addresses/{id}</c> requests so the content
        /// mapper can read structured city / region / country instead of parsing the iCIMS
        /// "value" string. Bounded by <see cref="IcimsConfig.MaxConcurrentRequests"/>.
        /// </summary>
        private async Task ResolveLocationAddressesAsync(IEnumerable<IcimsJob> jobs, CancellationToken cancellationToken)
        {
            var allLocations = new List<IcimsJobLocation>();

            foreach (var job in jobs)
            {
                if (job.JobLocation is { } primary)
                {
                    allLocations.Add(primary);
                }
                if (job.AdditionalLocations is { Count: > 0 } extras)
                {
                    foreach (var extra in extras)
                    {
                        if (extra.Location is { } extraLoc)
                        {
                            allLocations.Add(extraLoc);
                        }
                    }
                }
            }

            if (allLocations.Count == 0)
            {
                return;
            }

            var uniqueKeys = allLocations
                .Where(l => l.CompanyId > 0 && l.Id > 0)
                .Select(l => (l.CompanyId, l.Id))
                .Distinct()
                .ToList();

            if (uniqueKeys.Count == 0)
            {
                return;
            }

            await hubClientService.SendInfoAlertAsync($"Resolving {uniqueKeys.Count} unique iCIMS address(es)...", cancellationToken);

            async Task FetchThrottled((long CompanyId, long Id) key)
            {
                await detailFetchSemaphore.WaitAsync(cancellationToken);
                try
                {
                    await GetAddressAsync(key.CompanyId, key.Id, cancellationToken);
                }
                finally
                {
                    detailFetchSemaphore.Release();
                }
            }

            await Task.WhenAll(uniqueKeys.Select(FetchThrottled));

            // Attach the resolved address back onto every location instance that referenced it.
            foreach (var loc in allLocations)
            {
                if (loc.CompanyId > 0 && loc.Id > 0 && addressCache.TryGetValue((loc.CompanyId, loc.Id), out var pending))
                {
                    loc.Resolved = pending.IsCompletedSuccessfully ? pending.Result : await pending;
                }
            }
        }

        // --- IJobJsonService -------------------------------------------------

        public bool SupportsJobJson => true;

        public bool SupportsJobSearch => true;

        public async Task<string> GetJobJsonAsync(string id, CancellationToken cancellation = default)
        {
            var wrapper = await GetJobInternal(id, includeJson: true, cancellation);
            return wrapper.Json ?? string.Empty;
        }

        /// <summary>
        /// Back-office job search across the iCIMS tenant.
        /// </summary>
        /// <remarks>
        /// Three paths, in priority order:
        /// <list type="number">
        ///   <item><paramref name="id"/> set: direct <c>GET /jobs/{id}</c> — exact lookup, no search engine round-trip.</item>
        ///   <item><paramref name="reference"/> set: <c>POST /search/jobs</c> filtered by <c>job.jobnumber</c> (exact "contains" on the candidate-facing job number).</item>
        ///   <item><paramref name="keyword"/> set: <c>POST /search/jobs</c> filtered by <c>job.jobtitle</c> using the <c>=</c> "contains" operator.</item>
        /// </list>
        /// The search endpoint only returns <c>{id, self}</c>; titles/references are populated by a capped, throttled detail fan-out so the back-office grid has something useful to show.
        /// </remarks>
        public async Task<DataResponse<AtsJob>> SearchJobsAsync(string? id = null, string? reference = null, string? keyword = null, CancellationToken cancellation = default)
        {
            var response = new DataResponse<AtsJob>();

            if (!string.IsNullOrWhiteSpace(id))
            {
                var single = await GetJob(id, cancellation);
                if (single.Success && single.Model is { } job)
                {
                    response.Data = [MapToAtsJob(job)];
                }
                else
                {
                    response.Alerts.Add(new AlertModel(AlertType.Warning, single.StatusCode == HttpStatusCode.NotFound
                        ? $"No iCIMS job found with id '{id}'."
                        : $"iCIMS job lookup failed: {single.ErrorMessage}"));
                }
                return response;
            }

            string? filterName = null;
            string? filterValue = null;

            if (!string.IsNullOrWhiteSpace(reference))
            {
                response.Alerts.Add(new AlertModel(AlertType.Warning, "Search by reference is not supported. You can only search by numeric ID or keyword."));
                return response;
            }
            else if (!string.IsNullOrWhiteSpace(keyword))
            {
                filterName = "job.jobtitle";
                filterValue = keyword.Trim();
            }

            if (filterName is null || filterValue is null)
            {
                response.Alerts.Add(new AlertModel(AlertType.Warning, "Provide an id, reference, or keyword to search iCIMS jobs."));
                return response;
            }

            var payload = new
            {
                filters = new[]
                {
                    new { name = filterName, value = new[] { filterValue }, @operator = "=" },
                },
                @operator = "&",
            };

            var searchResponse = await restClient.Post<IcimsJobSearchResponse>("search/jobs", payload, cancellationToken: cancellation);

            if (!searchResponse.Success)
            {
                response.Alerts.Add(new AlertModel(AlertType.Danger, $"iCIMS job search failed ({(int)searchResponse.StatusCode}): {searchResponse.ErrorMessage}"));
                return response;
            }

            var results = searchResponse.Model?.SearchResults ?? [];

            if (results.Count == 0)
            {
                response.Alerts.Add(new AlertModel(AlertType.Info, "No iCIMS jobs matched the search."));
                response.Data = [];
                return response;
            }

            const int MaxBackOfficeResults = 25;
            var truncated = results.Count > MaxBackOfficeResults;
            if (truncated)
            {
                results = results.Take(MaxBackOfficeResults).ToList();
            }

            var detailTasks = results.Select(r => FetchJobThrottledAsync(r.Id.ToString(), cancellation));
            var details = await Task.WhenAll(detailTasks);

            var jobs = new List<AtsJob>(details.Length);
            foreach (var detail in details)
            {
                if (detail.Success && detail.Model is { } job)
                {
                    jobs.Add(MapToAtsJob(job));
                }
            }

            response.Data = jobs;

            if (truncated)
            {
                response.Alerts.Add(new AlertModel(AlertType.Info, $"Showing first {MaxBackOfficeResults} matches — refine your search to see fewer."));
            }

            return response;
        }

        private static AtsJob MapToAtsJob(IcimsJob job)
        {
            return new AtsJob
            {
                Id = job.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Title = job.JobTitle,
                Reference = job.JobIdRef ?? string.Empty,
                Status = job.Folder?.Value ?? string.Empty,
                Location = job.JobLocation?.Value ?? string.Empty,
                Created = job.CreatedDate?.UtcDateTime,
                Updated = job.UpdatedDate?.UtcDateTime,
            };
        }

        // --- IAtsConfigService -----------------------------------------------

        public string EndpointUrl => config.Value.ApiBaseUri.ToString();

        public string Username => $"{config.Value.ServiceName} ({config.Value.CustomerId})";

        public string GetConfigJson() => JsonSerializer.Serialize(config.Value);

        // --- IRawAtsResponseService -----------------------------------------

        public bool SupportsRawResponse => false;

        public Task<IActionResult> GetRawAtsResponse(CancellationToken cancellationToken = default) =>
            Task.FromResult<IActionResult>(new NotFoundResult());
    }
}
