using Google.Api.Gax.Grpc;
using Google.Cloud.Talent.V4;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Services;
using Ph.Gts.Api.Models;
using Umbraco.Cms.Core.Cache;

namespace Ph.Gts.Api.Services
{
    /// <summary>
    /// Service for searching jobs in Google Talent Solutions
    /// </summary>
    public sealed class GtsSearchService
    {
        private readonly IOptions<GtsConfig> config;
        private readonly GtsClientBuilderService clientBuilderService;
        private readonly GtsSearchBuilder searchBuilder;
        private readonly ISessionManager sessionManager;
        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly AppCaches appCaches;
        private readonly GtsIdMapperService gtsIdMapperService;
        private readonly ILogger<GtsSearchService> logger;

        public GtsSearchService(IOptions<GtsConfig> gtsConfig, GtsClientBuilderService clientBuilderService, GtsSearchBuilder searchBuilder, ISessionManager sessionManager,
            IHttpContextAccessor httpContextAccessor, AppCaches appCaches, GtsIdMapperService gtsIdMapperService, ILogger<GtsSearchService> logger)
        {
            this.config = gtsConfig;
            this.clientBuilderService = clientBuilderService;
            this.searchBuilder = searchBuilder;
            this.sessionManager = sessionManager;
            this.httpContextAccessor = httpContextAccessor;
            this.appCaches = appCaches;
            this.gtsIdMapperService = gtsIdMapperService;
            this.logger = logger;
        }

        /// <summary>
        /// Searches jobs in the current tenant using the given criteria
        /// </summary>
        /// <param name="criteria">The criteria</param>
        /// <param name="context">The current HTTP context</param>
        /// <param name="callSettings">Optional call settings that can be used to configure timepout etc.</param>
        /// <param name="disableSettingOfSession">Set to <c>true</c> to skip saving the request ID to the session. Useful when calling from background tasks where session is not available (e.g. job alerts).</param>
        /// <returns>A search response</returns>
        public async Task<GtsSearchResponse> SearchJobsAsync(GtsSearchCriteria criteria, CallSettings? callSettings = null, bool disableSettingOfSession = false, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var jobServiceClient = await clientBuilderService.GetJobServiceClientAsync(cancellationToken);

            var context = httpContextAccessor.HttpContext;

            // If it's a suspected bot return cached jobs

            if (context?.Request != null && context.Request.IsProbablyABot(checkCookies: false))
            {
                return await GetCachedPageOfJobs(jobServiceClient, cancellationToken);
            }

            try
            {
                var searchRequest = await searchBuilder.BuildJobSearchRequestAsync(criteria, context); // build request query

                var response = new GtsSearchResponse(searchRequest)
                {
                    SearchResponse = callSettings != null ?
                                await jobServiceClient.SearchJobsAsync(searchRequest, callSettings) :
                                await jobServiceClient.SearchJobsAsync(searchRequest, cancellationToken) // execute the search
                }; // add request to reponse so we can access later

                if (!disableSettingOfSession && sessionManager.HasSession && response.SearchResponse?.Metadata?.RequestId != null)
                {
                    sessionManager.Session.SetString(GtsConfig.RequestIdSessionKey, response.SearchResponse.Metadata.RequestId);
                }

                return response;
            }
            catch (Grpc.Core.RpcException grpcEx)
            {
                logger.LogError(grpcEx, "RpcException Error with search jobs");
                return await GetCachedPageOfJobs(jobServiceClient, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "General error with search jobs");
                return await GetCachedPageOfJobs(jobServiceClient, cancellationToken);
            }
        }

        /// <summary>
        /// Gets a single job by it's job reference (ATS requisition ID) when you don't know the internal name
        /// </summary>
        /// <param name="reference">The reference / ID</param>
        /// <param name="callSettings">Optional call settings that can be used to configure timepout etc.</param>
        /// <returns>A job or null if not found</returns>
        /// <remarks>
        /// For efficiency this tries to first use the <see cref="GtsIdMapperService"/> to get the internal name
        /// It also uses a short memory cache for the jobs
        /// </remarks>
        public async Task<Job?> GetJobByReferenceAsync(string reference, CallSettings? callSettings = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrEmpty(reference) || reference.Length < 3)
            {
                return null;
            }

            var cacheKey = "GtsJob:" + reference;

            return await appCaches.RuntimeCache.GetCacheItemAsync(cacheKey, () => GetJob(reference, JobView.Full, callSettings), 5);

            async Task<Job?> GetJob(string reference, JobView view, CallSettings? callSettings)
            {
                Job? job;

                // First we try and get by ID by using the mapping from reference to JobName identifier, as this should be most efficient

                if (gtsIdMapperService.TryGetJobNameFromReference(reference, out JobName? jobName))
                {
                    job = await GetJobByIdentifierAsync(jobName, callSettings, cancellationToken: cancellationToken);

                    if (job != null)
                    {
                        return job;
                    }
                }

                // If that fails we use the less performant list jobs request

                var request = new ListJobsRequest()
                {
                    ParentAsTenantName = TenantName.FromProjectTenant(config.Value.ProjectId, config.Value.TenantId),
                    Filter = $"requisitionId=\"{reference}\"",
                    JobView = view,
                    PageSize = 1
                };

                try
                {
                    var jobServiceClient = await clientBuilderService.GetJobServiceClientAsync(cancellationToken);
                    var response = jobServiceClient.ListJobsAsync(request, callSettings);
                    job = await response.FirstOrDefaultAsync(cancellationToken);
                    return job;
                }
                catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
                {
                    logger.LogWarning(ex, "GTS: Could not retrieve the job by reference {reference} using ListJobsRequest as Not Found (404)", reference);
                }
                catch (RpcException ex)
                {
                    logger.LogError(ex, "GTS: Could not retrieve the job by reference {reference} using ListJobsRequest as returned {code} {status}", reference, ex.Status.StatusCode, ex.Status.Detail);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "GTS: Error when attempting to retrieve the job by reference {reference} using ListJobsRequest", reference);
                }

                return null;
            }
        }

        public async Task<Job?> GetJobByIdentifierAsync(JobName identifier, CallSettings? callSettings = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var jobServiceClient = await clientBuilderService.GetJobServiceClientAsync(cancellationToken);

            try
            {
                return await (callSettings != null ? jobServiceClient.GetJobAsync(identifier, callSettings) : jobServiceClient.GetJobAsync(identifier, cancellationToken));
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                logger.LogWarning(ex, "GTS: Could not retrieve the job {jobName} as Not Found (404)", identifier);
            }
            catch (RpcException ex)
            {
                logger.LogError(ex, "GTS: Could not retrieve the job {jobName} as returned {code} {status}", identifier, ex.Status.StatusCode, ex.Status.Detail);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "GTS: Error when attempting to retrieve the job {jobName}", identifier);
            }

            return null;
        }

        /// <summary>
        /// Gets multiple jobs by the requisition ID
        /// </summary>
        /// <param name="ids">The req ids list</param>
        /// <param name="view">The job view (defaults to Full as we need custom fields)</param>
        /// <param name="callSettings">Optional call settings that can be used to configure timepout etc.</param>
        /// <returns>An array of jobs or an empty array if none found</returns>
        /// <remarks>
        /// The max search query size is 255 chars so we need to split into multiple smaller requests
        /// We also use a short-term cache to avoid executing too many queries
        /// </remarks>
        public async Task<Job[]> GetMultipleJobsByReferenceAsync(IEnumerable<string> ids, JobView view = JobView.Full, CallSettings? callSettings = null, CancellationToken ct = default)
        {
            if (ids == null || !ids.Any())
            {
                return [];
            }

            ct.ThrowIfCancellationRequested();

            string cacheKey = "GtsMultipleJobs:" + string.Join(",", ids.OrderBy(x => x));

            return await appCaches.RuntimeCache.GetCacheItemAsync(cacheKey, () => GetJobs(ids, view, callSettings, ct), 1);

            async Task<Job[]> GetJobs(IEnumerable<string> ids, JobView view, CallSettings? callSettings, CancellationToken ct = default)
            {
                var jobServiceClient = await clientBuilderService.GetJobServiceClientAsync(ct);
                List<Task<SearchJobsResponse>> searchTasks = [];
                List<string> currentChunk = [];
                int currentQueryLength = 0;
                const int maxQueryLength = 255; // Hard limit
                const string orSeparator = " OR ";

                foreach (var id in ids)
                {
                    // Calculate the length of this ID in the query: req:"ID"
                    int idQueryLength = $"req:\"{id}\"".Length;

                    // If adding this ID (plus an " OR " if needed) exceeds the limit, process the current chunk.
                    int lengthWithSeparator = (currentChunk.Count > 0 ? orSeparator.Length : 0) + idQueryLength;

                    if (currentQueryLength + lengthWithSeparator > maxQueryLength && currentChunk.Count > 0)
                    {
                        // Add the current chunk as a task and start a new one
                        searchTasks.Add(CreateSearchTask(currentChunk, jobServiceClient, view, callSettings, ct));
                        currentChunk.Clear();
                        currentQueryLength = 0;
                    }

                    // Add the new ID to the (potentially new) chunk
                    currentChunk.Add(id);
                    currentQueryLength += (currentChunk.Count > 1 ? orSeparator.Length : 0) + idQueryLength;
                }

                // Add the final chunk if any IDs are left
                if (currentChunk.Count > 0)
                {
                    searchTasks.Add(CreateSearchTask(currentChunk, jobServiceClient, view, callSettings, ct));
                }

                var results = await Task.WhenAll(searchTasks); // execute tasks
                return results.SelectMany(x => x.MatchingJobs.Select(m => m.Job)).ToArray();
            }

            Task<SearchJobsResponse> CreateSearchTask(IEnumerable<string> chunkIds, JobServiceClient client, JobView view, CallSettings? callSettings, CancellationToken ct)
            {
                var request = new SearchJobsRequest()
                {
                    JobView = view,
                    DiversificationLevel = SearchJobsRequest.Types.DiversificationLevel.Disabled,
                    SearchMode = SearchJobsRequest.Types.SearchMode.JobSearch,
                    KeywordMatchMode = SearchJobsRequest.Types.KeywordMatchMode.KeywordMatchDisabled,
                    EnableBroadening = false,
                    ParentAsTenantName = TenantName.FromProjectTenant(config.Value.ProjectId, config.Value.TenantId),
                    RequestMetadata = new RequestMetadata()
                    {
                        AllowMissingIds = true,
                    },
                    JobQuery = new JobQuery()
                    {
                        DisableSpellCheck = true,
                        Query = string.Join(" OR ", chunkIds.Select(r => $"req:\"{r}\""))
                    }
                };

                return callSettings != null ? client.SearchJobsAsync(request, callSettings) : client.SearchJobsAsync(request, ct);
            }
        }

        /// <summary>
        /// An attempt to get jobs related to another job
        /// </summary>
        /// <param name="id">The original job requisition Id</param>
        /// <param name="maxJobs">The maximum number of related jobs to get</param>
        /// <param name="view">The job view which determines which fields to return</param>
        /// <param name="sameIndustry">Whether to limit to the same job categories as the original job</param>
        /// <param name="sameLocation">Whether to limit to the same address location as the original</param>
        /// <param name="radius">Optional search radius from the original job</param>
        /// <param name="callSettings">Optional RPC settings</param>
        /// <returns>An array of matching jobs. It is empty if none found.</returns>
        public async Task<Job[]> GetRelatedJobsAsync(string id, int maxJobs = 3, JobView view = JobView.Full, bool sameIndustry = true, bool sameLocation = true, int? radius = null, CallSettings? callSettings = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(id))
            {
                return [];
            }

            var job = await GetJobByReferenceAsync(id, callSettings, cancellationToken);

            return await GetRelatedJobsAsync(job, maxJobs, view, sameIndustry, sameLocation, radius, callSettings, cancellationToken);
        }

        /// <summary>
        /// An attempt to get jobs related to another job
        /// </summary>
        /// <param name="id">The original job requisition Id</param>
        /// <param name="maxJobs">The maximum number of related jobs to get</param>
        /// <param name="view">The job view which determines which fields to return</param>
        /// <param name="sameIndustry">Whether to limit to the same job categories as the original job</param>
        /// <param name="sameLocation">Whether to limit to the same adminstrative area as the original</param>
        /// <param name="radius">Optional search radius from the original job</param>
        /// <param name="callSettings">Optional RPC settings</param>
        /// <returns>An array of matching jobs. It is empty if none found.</returns>
        public async Task<Job[]> GetRelatedJobsAsync(Job? job, int maxJobs = 3, JobView view = JobView.Full, bool sameIndustry = true, bool sameLocation = false, int? radius = null, CallSettings? callSettings = null, CancellationToken cancellationToken = default)
        {
            if (job == null)
            {
                return [];
            }

            if (maxJobs > 8)
            {
                maxJobs = 8;
            }

            try
            {
                var criteria = new GtsSearchCriteria()
                {
                    SearchTerm = CreateRelatedSearchTerm(job),
                    Radius = radius,
                    SearchMode = SearchJobsRequest.Types.SearchMode.JobSearch,
                    PageSize = maxJobs + 1,
                    JobViewBreadth = view,
                    EnableBroadening = true
                };

                if (sameIndustry)
                {
                    criteria.JobCategories = job.DerivedInfo.JobCategories.ToList();
                }

                if (sameLocation)
                {
                    criteria.Address = string.Join(", ", job.DerivedInfo.Locations.Select(x => $"{x.PostalAddress.AdministrativeArea}, {x.PostalAddress.RegionCode}"));
                }

                var response = await this.SearchJobsAsync(criteria, callSettings, cancellationToken: cancellationToken);

                if (response.HasResponse)
                {
                    return response.SearchResponse.MatchingJobs.Select(x => x.Job).
                        Where(j => !j.RequisitionId.Equals(job.RequisitionId, StringComparison.OrdinalIgnoreCase)).Take(maxJobs).ToArray();
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error retrieving related jobs for job {job} {id}", job.Title, job.RequisitionId);
            }

            return [];
        }

        /// <summary>
        /// Generates a search term string based on the job's title and department.
        /// The method creates a search query to match the job title, department, and individual words in the title (removing stop words).
        /// </summary>
        /// <param name="job">The job to construct the search term from</param>
        /// <returns>
        /// A search term string constructed as:
        /// - [Title] OR [Department] (for single-word titles)
        /// - [Title] OR [Department] OR [Word1] OR [Word2] ... (for multi-word titles)
        /// Returns an empty string if the job title is null or empty.
        /// </returns>       
        private static string CreateRelatedSearchTerm(Job job)
        {
            if (string.IsNullOrEmpty(job?.Title))
                return string.Empty;

            var splitSearchTerms = StringHelper.SplitIntoWords(job.Title, removeStopWords: true).ToArray();

            if (splitSearchTerms.Length == 1)
            {
                return $"{job.Title} OR {job.Department}";
            }

            return $"{job.Title} OR {job.Department} OR {string.Join(" OR ", splitSearchTerms)}";
        }

        /// <summary>
        /// This returns the first page of jobs that can be served from cache
        /// </summary>
        /// <param name="jobServiceClient">The job search client</param>
        /// <returns>A search response</returns>
        private async Task<GtsSearchResponse> GetCachedPageOfJobs(JobServiceClient jobServiceClient, CancellationToken cancellationToken = default)
        {
            var searchRequest = searchBuilder.BuildBotJobSearchRequest();

            var response = new GtsSearchResponse(searchRequest)
            {
                SearchResponse = await appCaches.RuntimeCache.GetCacheItemAsync("GtsSearchCached", () => jobServiceClient.SearchJobsAsync(searchRequest, cancellationToken), 5),
                NotCacheable = true
            };

            return response;
        }
    }
}
