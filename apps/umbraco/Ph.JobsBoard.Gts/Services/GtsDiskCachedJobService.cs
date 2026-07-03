using System.Collections.Concurrent;
using System.Text.Json;
using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Extensions;
using Ph.Gts.Api.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Service that caches GTS jobs and their related jobs on disk (as JSON)
    /// </summary>
    public sealed class GtsDiskCachedJobService : DiskCachedJobServiceBase
    {
        /// <summary>
        /// Servializer options for reading/writing JSON to disk. Adds protobuf support.
        /// </summary>
        private static readonly JsonSerializerOptions JsonOpts = CreateJsonOptions();

        private static JsonSerializerOptions CreateJsonOptions()
        {
            var opts = new JsonSerializerOptions { IgnoreReadOnlyProperties = false };
            opts.AddProtobufSupport();
            return opts;
        }

        // One task per cache key while fetching/writing to disk or service.
        private static readonly ConcurrentDictionary<string, Lazy<Task<GtsJobWithRelated?>>> Inflight = new();

        private readonly GtsSearchService jobsService;
        private readonly IRelatedJobsService relatedJobsService;
        private readonly IJobMapperService<GtsJobWithRelated> jobMapperService;
        private readonly ICacheManagementService<Job> cacheManagementService;
        private readonly IMemoryCache memoryCache;
        private readonly IPublishedValueFallback publishedValueFallback;

        public GtsDiskCachedJobService(GtsSearchService jobsService, IRelatedJobsService relatedJobsService, IJobMapperService<GtsJobWithRelated> jobMapperService,
            ILogger<GtsDiskCachedJobService> logger, ICacheManagementService<Job> cacheManagementService, IMemoryCache memoryCache,
            IPublishedValueFallback publishedValueFallback)
            : base(logger)
        {
            this.jobsService = jobsService ?? throw new ArgumentNullException(nameof(jobsService));
            this.relatedJobsService = relatedJobsService ?? throw new ArgumentNullException(nameof(relatedJobsService));
            this.jobMapperService = jobMapperService ?? throw new ArgumentNullException(nameof(jobMapperService));
            this.cacheManagementService = cacheManagementService ?? throw new ArgumentNullException(nameof(cacheManagementService));
            this.memoryCache = memoryCache;
            this.publishedValueFallback = publishedValueFallback ?? throw new ArgumentNullException(nameof(publishedValueFallback));
        }

        public override async Task<JobDetail?> GetJobById(JobDetail currentJob, string id, HttpRequest request, string culture, bool includeRelated, CancellationToken ct = default)
        {
            if (!IsValidId(id)) return null;

            // Guardrails
            if (request.IsMalicious())
            {
                logger.LogDebug("Cached job service detected malicious request so returning null…");
                return null;
            }

            var isBadBot = request.IsABadBot();

            // Only allow related generation if caller wants it and not a bad bot
            var allowRelated = includeRelated && !isBadBot;

            var result = await GetHotAsync(id, culture, allowRelated, ct);
            if (result is null) return null;

            // Map onto a per-request copy. currentJob is the "job detail" page model resolved from
            // Umbraco's shared published cache (siteService.GetJobDetailPage()), so it is the same
            // instance across all concurrent requests. Mutating it directly lets overlapping requests
            // overwrite each other's job data (returning the wrong job). Wrapping it in a fresh
            // JobDetail per request mirrors what the content finder does for the rendered path.
            var job = new JobDetail(currentJob, publishedValueFallback);
            jobMapperService.MapToUmbracoJob(result, job, request, culture);
            return job;
        }

        public override async Task<AzureJob?> GetJobById(string id, CancellationToken ct = default)
        {
            if (!IsValidId(id)) return null;

            var result = await GetHotAsync(id, culture: "", includeRelated: false, ct);
            return result?.GtsJob?.ToAzureJob();
        }

        /// <summary>
        /// Gets a job from the short term "hot" in-memory cache, or from disk cache, or from the service if not cached.
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <param name="culture">The job culture</param>
        /// <param name="includeRelated">Whether to include related jobs</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>A job with related jobs (or null)</returns>
        private async Task<GtsJobWithRelated?> GetHotAsync(string id, string culture, bool includeRelated, CancellationToken ct)
        {
            var key = MemKey(id, culture, includeRelated);

            if (memoryCache.TryGetValue<GtsJobWithRelated>(key, out var cached))
                return cached;

            var lazy = Inflight.GetOrAdd(key, _ =>
                new Lazy<Task<GtsJobWithRelated?>>(async () =>
                {
                    try
                    {
                        var value = await GetOrFetchAsync(id, culture, includeRelated, ct);
                        if (value?.GtsJob is null) return null;

                        memoryCache.Set(key, value, MemoryCacheEntryOptions);
                        return value;
                    }
                    catch (OperationCanceledException)
                    {
                        // Do not log this. We rethrow so the request pipeline stops processing
                        throw;
                    }
                    finally
                    {
                        // Ensure the in-flight entry is cleared so future misses re-run
                        Inflight.TryRemove(key, out var _);
                    }
                }, LazyThreadSafetyMode.ExecutionAndPublication));

            return await lazy.Value;
        }

        /// <summary>
        /// Single path that returns cached job (and optionally related) or fetches &amp; caches them.
        /// </summary>
        private async Task<GtsJobWithRelated?> GetOrFetchAsync(string id, string culture, bool includeRelated, CancellationToken ct)
        {
            // Resolve paths
            string folder = cacheManagementService.GetCacheFolderNameFor(id);
            string folderPath = cacheManagementService.CreateCacheFolder(folder);
            string jobFilePath = cacheManagementService.GetPathToCachedContent(id, folderPath);
            string relatedFilePath = cacheManagementService.GetPathToCachedRelatedContent(id, folderPath);

            // First: try cache
            var fromCache = await TryLoadFromCacheAsync(id, culture, jobFilePath, relatedFilePath, includeRelated, ct);

            if (fromCache?.GtsJob != null)
            {
                logger.LogDebug("Read GTS job from disk cache after lock at {path}", jobFilePath);
                return fromCache;
            }

            // Fetch from GTS
            var gtsJob = await jobsService.GetJobByReferenceAsync(id, cancellationToken: ct);
            if (gtsJob is null) return null;

            var jobWithRelated = new GtsJobWithRelated { GtsJob = gtsJob };

            // Cache job
            var writeOk = await TryWriteJsonAsync(jobFilePath, gtsJob, JsonOpts, ct);
            if (writeOk)
            {
                logger.LogDebug("Wrote GTS job to disk cache at {path}", jobFilePath);
            }

            // Optionally fetch/cache related
            if (includeRelated)
            {
                jobWithRelated.RelatedJobs = await GetAndCacheRelatedJobsAsync(gtsJob, culture, relatedFilePath, ct);
            }

            return jobWithRelated;
        }

        private async Task<GtsJobWithRelated?> TryLoadFromCacheAsync(string id, string culture, string jobFilePath, string relatedFilePath, bool includeRelated, CancellationToken ct)
        {
            if (!File.Exists(jobFilePath)) return null;

            var job = await TryReadJsonAsync<Job>(jobFilePath, JsonOpts, ct);
            if (job is null) // helper already logged & attempted delete
            {
                return null;
            }

            var result = new GtsJobWithRelated { GtsJob = job };

            if (includeRelated)
            {
                if (File.Exists(relatedFilePath))
                {
                    var rel = await TryReadJsonAsync<IEnumerable<AzureJobResult>>(relatedFilePath, JsonOpts, ct);
                    result.RelatedJobs = rel ?? [];
                }
                else
                {
                    result.RelatedJobs = await GetAndCacheRelatedJobsAsync(job, culture, relatedFilePath, ct);
                }
            }

            return result;
        }

        private async Task<IEnumerable<AzureJobResult>> GetAndCacheRelatedJobsAsync(Job job, string culture, string relatedFilePath, CancellationToken ct)
        {
            try
            {
                var related = await relatedJobsService.GetRelatedJobsAsync(job, culture: culture, cancellationToken: ct) ?? [];

                var ok = await TryWriteJsonAsync(relatedFilePath, related, JsonOpts, ct);
                if (ok)
                {
                    logger.LogDebug("Wrote related GTS jobs to disk cache at {path}", relatedFilePath);
                }

                return related;
            }
            catch (OperationCanceledException)
            {
                // Do not log this. We rethrow so the request pipeline stops processing
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error retrieving/serialising related jobs for job {title} {id} {culture} at path {path}", job.Title, job.RequisitionId, culture, relatedFilePath);
                return [];
            }
        }
    }
}
