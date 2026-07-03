using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Extensions;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Service that caches Azure jobs and the associated related jobs on disk (as JSON)
    /// with a hot in-memory tier + in-flight coalescing.
    /// </summary>
    public sealed class AzureDiskCachedJobService : DiskCachedJobServiceBase
    {
        private readonly IAzureSearchService jobsService;
        private readonly IRelatedJobsService relatedJobsService;
        private readonly IJobMapperService<AzureJobWithRelated> jobMapperService;
        private readonly ICacheManagementService<AzureJob> cacheManagementService;
        private readonly SearchStateService searchState;
        private readonly IMemoryCache memoryCache;
        private readonly IPublishedValueFallback publishedValueFallback;

        // One task per cache key while fetching/writing to disk or service.
        private static readonly ConcurrentDictionary<string, Lazy<Task<AzureJobWithRelated?>>> Inflight = new();

        // Json options for serialisation - include readonly props
        private static JsonSerializerOptions JsonOpts { get; } = new() { IgnoreReadOnlyProperties = false };

        public AzureDiskCachedJobService(IAzureSearchService jobsService, IRelatedJobsService relatedJobsService, IJobMapperService<AzureJobWithRelated> jobMapperService,
            ILogger<AzureDiskCachedJobService> logger, ICacheManagementService<AzureJob> cacheManagementService, SearchStateService searchState, IMemoryCache memoryCache,
            IPublishedValueFallback publishedValueFallback)
            : base(logger)
        {
            this.jobsService = jobsService ?? throw new ArgumentNullException(nameof(jobsService));
            this.relatedJobsService = relatedJobsService ?? throw new ArgumentNullException(nameof(relatedJobsService));
            this.jobMapperService = jobMapperService ?? throw new ArgumentNullException(nameof(jobMapperService));
            this.cacheManagementService = cacheManagementService ?? throw new ArgumentNullException(nameof(cacheManagementService));
            this.searchState = searchState ?? throw new ArgumentNullException(nameof(searchState));
            this.memoryCache = memoryCache ?? throw new ArgumentNullException(nameof(memoryCache));
            this.publishedValueFallback = publishedValueFallback ?? throw new ArgumentNullException(nameof(publishedValueFallback));
        }

        public override async Task<JobDetail?> GetJobById(JobDetail currentJob, string id, HttpRequest request, string culture, bool includeRelated, CancellationToken ct = default)
        {
            if (!IsValidId(id)) return null;

            // Guardrails
            if (request.IsMalicious())
            {
                logger.LogDebug("Azure cached job service detected malicious request so returning null…");
                return null;
            }

            var isBadBot = request.IsABadBot();

            // Only allow related generation if caller wants it and not a bad bot and not reduced search state mode.
            var allowRelated = includeRelated && !isBadBot && !searchState.IsReduced;

            ct.ThrowIfCancellationRequested();

            var result = await GetHotAsync(id, culture, allowRelated, ct);
            if (result is null) return null;

            // Map onto a per-request copy. currentJob is the "job detail" page model resolved from
            // Umbraco's shared published cache (siteService.GetJobDetailPage()), so it is the same
            // instance across all concurrent requests. Mutating it directly lets overlapping requests
            // overwrite each other's job data (returning the wrong job). Wrapping it in a fresh
            // JobDetail per request mirrors what AzureJobContentFinder does for the rendered path.
            var job = new JobDetail(currentJob, publishedValueFallback);
            jobMapperService.MapToUmbracoJob(result, job, request, culture);
            return job;
        }

        public override async Task<AzureJob?> GetJobById(string id, CancellationToken ct = default)
        {
            if (!IsValidId(id)) return null;

            // Re-use the cache pipeline without related jobs
            var hot = await GetHotAsync(id, culture: "", includeRelated: false, ct);

            if (hot is not null)
            {
                return hot;
            }

            // Fallback to the service
            return await jobsService.GetVacancyByIdAsync<AzureJob>(id, cancellationToken: ct);
        }

        /// <summary>
        /// Gets a job from the short term "hot" in-memory cache, or from disk cache, or from the service if not cached.
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <param name="culture">The job culture</param>
        /// <param name="includeRelated">Whether to include related jobs</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>A job with related jobs (or null)</returns>
        private async Task<AzureJobWithRelated?> GetHotAsync(string id, string culture, bool includeRelated, CancellationToken ct)
        {
            var key = MemKey(id, culture, includeRelated);

            if (memoryCache.TryGetValue<AzureJobWithRelated>(key, out var cached))
                return cached;

            var lazy = Inflight.GetOrAdd(key, _ =>
                new Lazy<Task<AzureJobWithRelated?>>(
                    async () =>
                    {
                        try
                        {
                            var job = await GetOrFetchAsync(id, culture, includeRelated, ct);
                            if (job is null) return null;

                            memoryCache.Set(key, job, MemoryCacheEntryOptions);

                            return job;
                        }
                        // Catch cancellation first to bypass the error log, as not a "real" error
                        catch (OperationCanceledException)
                        {
                            // Do not log this. We rethrow so the request pipeline stops processing
                            throw;
                        }
                        finally
                        {
                            // Avoid unbounded growth of the Inflight dictionary
                            Inflight.TryRemove(key, out var _);
                        }
                    },
                    LazyThreadSafetyMode.ExecutionAndPublication));

            return await lazy.Value;
        }

        /// <summary>
        /// Gets a job from disk cache or from the service if not cached, and then caches it.
        /// </summary>
        private async Task<AzureJobWithRelated?> GetOrFetchAsync(string id, string culture, bool includeRelated, CancellationToken ct)
        {
            // Resolve disk paths once
            string folder = cacheManagementService.GetCacheFolderNameFor(id);
            string folderPath = cacheManagementService.CreateCacheFolder(folder);
            string jobFilePath = cacheManagementService.GetPathToCachedContent(id, folderPath);
            string relatedFilePath = cacheManagementService.GetPathToCachedRelatedContent(id, folderPath);

            // Try disk first
            var fromDisk = await TryLoadFromCacheAsync(id, culture, jobFilePath, relatedFilePath, includeRelated, ct);
            if (fromDisk is not null)
            {
                logger.LogDebug("Read Azure job from disk cache at {path}", jobFilePath);
                return fromDisk;
            }

            // Fetch from service
            var fetched = await jobsService.GetVacancyByIdAsync<AzureJobWithRelated>(id, cancellationToken: ct);
            if (fetched is null) return null;

            // Cache job object (without related) to the job file
            var wrote = await TryWriteJsonAsync(jobFilePath, fetched, JsonOpts, ct);
            if (wrote)
            {
                logger.LogDebug("Wrote Azure job to disk cache at {path}", jobFilePath);
            }

            // Optionally get & cache related jobs (respect SearchState settings)
            if (includeRelated)
            {
                fetched.RelatedJobs = await GetAndCacheRelatedJobsAsync(id, culture, relatedFilePath, ct);
            }

            return fetched;
        }

        /// <summary>
        /// Attempts to load a job (and optionally related jobs) from disk cache.
        /// </summary>
        private async Task<AzureJobWithRelated?> TryLoadFromCacheAsync(string id, string culture, string jobFilePath, string relatedFilePath, bool includeRelated, CancellationToken ct)
        {
            if (!File.Exists(jobFilePath)) return null;

            var vacancy = await TryReadJsonAsync<AzureJobWithRelated>(jobFilePath, JsonOpts, ct);
            if (vacancy is null) return null;

            if (includeRelated)
            {
                if (File.Exists(relatedFilePath))
                {
                    var rel = await TryReadJsonAsync<IEnumerable<AzureJobResult>>(relatedFilePath, JsonOpts, ct);
                    vacancy.RelatedJobs = rel ?? [];
                }
                else if (!searchState.IsReduced)
                {
                    vacancy.RelatedJobs = await GetAndCacheRelatedJobsAsync(id, culture, relatedFilePath, ct);
                }
            }

            return vacancy;
        }

        /// <summary>
        /// Attempts to get related jobs from the service and cache them to disk.
        /// </summary>
        private async Task<IEnumerable<AzureJobResult>> GetAndCacheRelatedJobsAsync(string id, string culture, string relatedFilePath, CancellationToken ct)
        {
            try
            {
                // If search is currently unhealthy, don’t even attempt related
                if (searchState.IsCircuitOpen || searchState.IsReduced)
                {
                    return [];
                }

                var related = await relatedJobsService.GetRelatedJobsAsync(id, culture: culture, cancellationToken: ct) ?? [];

                // Important: don’t cache “empty” if we might be in an outage / degraded state
                if (!related.Any())
                {
                    // cache empties only when healthy.
                    if (searchState.IsCircuitOpen || searchState.IsReduced)
                    {
                        return related;
                    }

                    // still cache empty when healthy
                    // (often fine: "no similar jobs" is a legit outcome)
                }

                var ok = await TryWriteJsonAsync(relatedFilePath, related, JsonOpts, ct);
                if (ok)
                {
                    logger.LogDebug("Wrote related jobs for {id} to disk cache at {path}", id, relatedFilePath);
                }

                return related;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // If this failed, do NOT write anything; serve empty in-memory only
                logger.LogError(ex, "Error retrieving/serialising related jobs for {id} ({culture}) at {path}", id, culture, relatedFilePath);
                return [];
            }
        }

    }
}
