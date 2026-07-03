using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Search;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Controllers.JobBoard.Constants;
using Ph.ContentApi.Controllers.JobBoard.Models;
using Ph.ContentApi.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Api.Models;
using Ph.JobsBoard.Facets;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using AzureSearchDocuments = Azure.Search.Documents;

namespace Ph.ContentApi.Controllers.JobBoard
{
    /// <summary>
    /// API controller for job search operations.
    /// Provides endpoints for searching jobs, retrieving job details, and getting filter metadata.
    /// </summary>
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.JobBoard)]
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("jobs")]
    public class JobSearchApiController : ContentApiControllerBase
    {
        private readonly IJobSearchService<AzureJobResult> jobSearchService;
        private readonly IJobBoardDataService jobBoardDataService;
        private readonly IRelatedJobsService relatedJobsService;
        private readonly ICachedJobService cachedJobService;
        private readonly IJobFacetService? jobFacetService;
        private readonly ISearchFilterBuilder filterBuilder;
        private readonly IJobBoardSiteService siteService;
        private readonly IAzureSearchService azureSearchService;
        private readonly IOptions<AzureSearchConfig> azureSearchConfig;
        private readonly IJobResultLocalizer jobResultLocalizer;
        private readonly ILogger<JobSearchApiController> logger;

        private static readonly string[] AllJobsGeoSelectFields =
        [
            nameof(AzureJobResult.Id),
            nameof(AzureJobResult.Title),
            nameof(AzureJobResult.Urls),
            nameof(AzureJobResult.Teams),
            nameof(AzureJobResult.Locations),
            nameof(AzureJobResult.DisplayDate)
        ];

        private static readonly string[] AllJobsSitemapSelectFields =
        [
            nameof(AzureJobResult.Id),
            nameof(AzureJobResult.Urls),
            nameof(AzureJobResult.UpdateDate),
            nameof(AzureJobResult.DisplayDate)
        ];

        /// <summary>
        /// Hardcoded display configuration for job search results
        /// Defines which fields to show on search result job cards and how to render them
        /// Order matters - fields are displayed in the order they appear in the list
        /// </summary>
        private static readonly List<FieldDisplayConfig> SearchResultDisplayConfig =
        [
            new() { Field = "teams", Icon = FrontendIcons.Briefcase, Format = FieldDisplayFormat.String },
            new() { Field = "locations", Icon = FrontendIcons.MapPin, Format = FieldDisplayFormat.String },
            new() { Field = "displayDate", Icon = FrontendIcons.Clock, Format = FieldDisplayFormat.Date },
            new() { Field = "division", Format = FieldDisplayFormat.String },
            new() { Field = "workPattern", Format = FieldDisplayFormat.String },
            new() { Field = "contractType", Format = FieldDisplayFormat.String }
        ];

        /// <summary>
        /// Hardcoded display configuration for job summaries (recommended, saved, recently viewed, batch)
        /// Defines which fields to show on job summary cards and how to render them
        /// Order matters - fields are displayed in the order they appear in the list
        /// </summary>
        private static readonly List<FieldDisplayConfig> JobSummaryDisplayConfig =
        [
            new() { Field = "teams", Icon = FrontendIcons.Briefcase, Format = FieldDisplayFormat.String },
            new() { Field = "locations", Icon = FrontendIcons.MapPin, Format = FieldDisplayFormat.String }
        ];

        /// <summary>
        /// Hardcoded display configuration for job detail pages
        /// Defines which fields to show in the masthead banner and how to render them
        /// Order matters - fields are displayed in the order they appear in the list
        /// </summary>
        private static readonly JobDetailDisplayMetadata JobDetailDisplayConfig = new()
        {
            MastFields =
            [
                new() { Field = "teamLinks", Icon = FrontendIcons.Briefcase, Format = FieldDisplayFormat.Link },
                new() { Field = "locationLinks", Icon = FrontendIcons.MapPin, Format = FieldDisplayFormat.LocationLink },
                new() { Field = "division", Format = FieldDisplayFormat.String },
                new() { Field = "publishedDate", Icon = FrontendIcons.Clock, Format = FieldDisplayFormat.Date },
                new() { Field = "workPattern", Icon = null, Format = FieldDisplayFormat.String },
                new() { Field = "contractType", Icon = null, Format = FieldDisplayFormat.String }
            ],
            RelatedJobFields =
            [
                new() { Field = "teams", Icon = FrontendIcons.Briefcase, Format = FieldDisplayFormat.String },
                new() { Field = "locations", Icon = FrontendIcons.MapPin, Format = FieldDisplayFormat.String }
            ],
            ExpandedFields =
            [
                // Sample fields - update with actual requirements once confirmed
                // These field names must match properties on JobDetail model
                new() { Field = "locationLinks", Label = "Locations", Icon = FrontendIcons.MapPin, Format = FieldDisplayFormat.LocationLink },
                new() { Field = "teamLinks", Label = "Teams", Icon = FrontendIcons.Briefcase, Format = FieldDisplayFormat.Link },
                new() { Field = "employmentType", Label = "Employment Type", Format = FieldDisplayFormat.String },
                new() { Field = "experienceLevel", Label = "Experience Level", Format = FieldDisplayFormat.String },
                new() { Field = "company", Label = "Company", Icon = FrontendIcons.Building, Format = FieldDisplayFormat.String },
                new() { Field = "division", Label = "Division", Format = FieldDisplayFormat.String },
                new() { Field = "workPattern", Label = "Work Pattern", Format = FieldDisplayFormat.String },
                new() { Field = "contractType", Label = "Contract Type", Format = FieldDisplayFormat.String }
            ]
        };

        /// <summary>
        /// Initializes a new instance of the <see cref="JobSearchApiController"/> class.
        /// </summary>
        /// <param name="httpContextAccessor">HTTP context accessor</param>
        /// <param name="contentJsonSerializationService">Content JSON serialization service</param>
        /// <param name="defaultLanguageService">Default language service for culture handling</param>
        /// <param name="umbracoContextFactory">Umbraco context factory for setting published content</param>
        /// <param name="publishedRouter">Published router for creating requests</param>
        /// <param name="jobSearchService">Job search service</param>
        /// <param name="jobBoardDataService">Job board data service for filter metadata</param>
        /// <param name="relatedJobsService">Related jobs service for personalized recommendations</param>
        /// <param name="cachedJobService">Cached job service for retrieving jobs with caching</param>
        /// <param name="jobFacetService">Optional job facet service for Azure Search facets</param>
        /// <param name="filterBuilder">Search filter builder for building OData filters</param>
        /// <param name="siteService">Site service for retrieving site configuration</param>
        /// <param name="azureSearchService">Azure Search service for direct job retrieval</param>
        /// <param name="azureSearchConfig">Azure Search configuration</param>
        /// <param name="logger">Logger instance</param>
        public JobSearchApiController(
            IHttpContextAccessor httpContextAccessor,
            IContentJsonSerializationService contentJsonSerializationService,
            IDefaultLanguageService defaultLanguageService,
            IUmbracoContextFactory umbracoContextFactory,
            IPublishedRouter publishedRouter,
            IJobSearchService<AzureJobResult> jobSearchService,
            IJobBoardDataService jobBoardDataService,
            IRelatedJobsService relatedJobsService,
            ICachedJobService cachedJobService,
            IJobFacetService? jobFacetService,
            ISearchFilterBuilder filterBuilder,
            IJobBoardSiteService siteService,
            IAzureSearchService azureSearchService,
            IOptions<AzureSearchConfig> azureSearchConfig,
            IJobResultLocalizer jobResultLocalizer,
            ILogger<JobSearchApiController> logger,
            IPublicAccessService publicAccessService,
            IPublishedUrlProvider publishedUrlProvider)
            : base(httpContextAccessor, contentJsonSerializationService, defaultLanguageService, publicAccessService, publishedUrlProvider, umbracoContextFactory, publishedRouter)
        {
            this.jobSearchService = jobSearchService;
            this.jobBoardDataService = jobBoardDataService;
            this.relatedJobsService = relatedJobsService;
            this.cachedJobService = cachedJobService ?? throw new ArgumentNullException(nameof(cachedJobService));
            this.jobFacetService = jobFacetService;
            this.filterBuilder = filterBuilder;
            this.siteService = siteService;
            this.azureSearchService = azureSearchService ?? throw new ArgumentNullException(nameof(azureSearchService));
            this.azureSearchConfig = azureSearchConfig;
            this.jobResultLocalizer = jobResultLocalizer ?? throw new ArgumentNullException(nameof(jobResultLocalizer));
            this.logger = logger;
        }

        /// <summary>
        /// Searches for jobs based on the provided criteria.
        /// Returns paginated results.
        /// </summary>
        /// <param name="acceptLanguage">Optional culture code (e.g., en-US, es, fr) from Accept-Language header</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Search results with jobs and optional filter metadata</returns>
        /// <response code="200">Returns the search results</response>
        /// <response code="400">Invalid request parameters</response>
        /// <response code="500">Internal server error occurred</response>
        [HttpPost("search")]
        [ProducesResponseType(typeof(JobSearchResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> SearchJobs(
            [FromBody] JobSearchCriteria criteria,
            [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Set culture from Accept-Language header or use default
                var culture = DefaultLanguageService.SetCultureOrDefault(acceptLanguage);

                // Validate and enforce constraints
                if (criteria.PageSize > 50)
                    criteria.PageSize = 50;

                if (criteria.CurrentPage < 1 || criteria.CurrentPage > 500)
                    criteria.CurrentPage = 1;

                // Determine if we need facets
                var includeFacets = criteria.IncludeFilters && azureSearchConfig.Value.UseFacetsForFilters;

                // Perform search (single Azure call - gets both results and facets)
                var searchResponse = await jobSearchService.SearchJobsAsync(
                    criteria,
                    culture,
                    useCache: false,
                    disableSettingOfSession: true,
                    includeFacets: includeFacets,
                    cancellationToken: cancellationToken);

                // Apply culture-specific value substitution before mapping (no-op when multilingual is disabled).
                jobResultLocalizer.ApplyAll(searchResponse.PagedResults.Items, culture);

                // Map results to response models using display config
                var jobs = searchResponse.PagedResults.Items
                    .Select(job => JobResult.FromAzureJobResult(job, culture, SearchResultDisplayConfig))
                    .ToList();

                // Calculate pagination info
                var totalPages = (int)Math.Ceiling((double)searchResponse.TotalCount / criteria.PageSize);

                // Build response
                var response = new JobSearchResponse
                {
                    TotalCount = searchResponse.TotalCount,
                    Page = criteria.CurrentPage,
                    PageSize = criteria.PageSize,
                    TotalPages = totalPages,
                    Jobs = jobs,
                };

                // Include filter metadata with counts if requested
                if (criteria.IncludeFilters)
                {
                    // Get lookups (always needed for complete list of filter values)
                    var lookups = jobBoardDataService.GetJobSearchLookUps(criteria, culture);

                    // Check if facets are enabled and were included in search response
                    if (azureSearchConfig.Value.UseFacetsForFilters && searchResponse is IJobSearchFacetsResponse facetsResponse && facetsResponse.Facets != null)
                    {
                        // Facets already retrieved from search - no separate Azure call needed
                        response.Filters = JobFiltersResponse.FromJobSearchFacets(lookups, facetsResponse.Facets);
                    }
                    else
                    {
                        // Legacy approach: Use lookups only (no counts)
                        response.Filters = JobFiltersResponse.FromJobSearchLookUps(lookups);
                    }
                }

                // Include debug info if requested
                if (criteria.DebugMode && searchResponse.DebugInfo != null)
                {
                    response.DebugInfo = searchResponse.DebugInfo.ToString();
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                return InternalError(logger, ex, "job search");
            }
        }

        /// <summary>
        /// Get personalized job recommendations based on viewed jobs.
        /// This is a stateless endpoint where the client provides viewed jobs with view counts.
        /// </summary>
        /// <param name="request">Viewed jobs with view counts</param>
        /// <param name="acceptLanguage">Optional culture code (e.g., en-US, es, fr) from Accept-Language header</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>List of recommended jobs with display metadata</returns>
        /// <response code="200">Returns the recommended jobs</response>
        /// <response code="400">Invalid request parameters</response>
        /// <response code="500">Internal server error occurred</response>
        [HttpPost("recommended")]
        [ProducesResponseType(typeof(RecommendedJobsResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetRecommendedJobs(
            [FromBody] RecommendedJobsRequest request,
            [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // 1. Set culture
                var culture = DefaultLanguageService.SetCultureOrDefault(acceptLanguage);

                // 2. Validate request - return empty response if no viewed jobs provided
                if (request.ViewedJobs == null || request.ViewedJobs.Count == 0)
                {
                    return Ok(new RecommendedJobsResponse
                    {
                        TotalCount = 0,
                        Jobs = []
                    });
                }

                // 3. Build PersonalisationData from request
                var personalisationData = new PersonalisationData();
                foreach (var viewedJob in request.ViewedJobs)
                {
                    personalisationData.ViewJobIds[viewedJob.JobId] = viewedJob.ViewCount;
                }

                // 4. Get related jobs using existing service
                var relatedJobs = await relatedJobsService.GetRelatedJobsAsync(
                    personalisationData,
                    request.MaxJobs,
                    culture,
                    cancellationToken);

                // 5. Apply culture-specific value substitution and map to JobResult.
                jobResultLocalizer.ApplyAll(relatedJobs, culture);

                var jobs = relatedJobs
                    .Select(job => JobResult.FromAzureJobResult(job, culture, JobSummaryDisplayConfig))
                    .ToList();

                // 6. Build response
                var response = new RecommendedJobsResponse
                {
                    TotalCount = jobs.Count,
                    Jobs = jobs
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return InternalError(logger, ex, "getting recommended jobs");
            }
        }

        /// <summary>
        /// Gets a single job by its ID.
        /// Returns full job details including description, salary, and all standard fields with display metadata.
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <param name="acceptLanguage">Optional culture code (e.g., en-US, es, fr) from Accept-Language header</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Job detail with display metadata configuration</returns>
        /// <response code="200">Returns the job detail with display metadata</response>
        /// <response code="404">Job not found</response>
        /// <response code="500">Internal server error occurred</response>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(JobDetailWithMetadata), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetJob(
            string id,
            [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // 1. Validate input
                if (string.IsNullOrWhiteSpace(id))
                {
                    return NotFound(new { message = "Job ID is required" });
                }

                var jobDetail = this.siteService.GetJobDetailPage();

                if (jobDetail == null)
                {
                    return NotFound(new { message = $"Job detail page not found" });
                }

                // 2. Set culture
                var culture = DefaultLanguageService.SetCultureOrDefault(acceptLanguage);

                // 3. Retrieve job from cached service (uses multi-tier caching)
                // Culture-specific field substitution is applied automatically in AzureJobMapperService
                var job = await cachedJobService.GetJobById(jobDetail, id, Request, culture, cancellationToken: cancellationToken);

                // 4. Handle not found
                if (job == null)
                {
                    return NotFound(new { message = $"Job with ID '{id}' not found" });
                }

                // 5. Set the current published content for proper context
                await SetCurrentPublishedContent(job);

                // 6. Serialize job and wrap in response
                var serializedJob = await this.ContentJsonSerializationService.SerializeToModelAsync(job);
                var response = new JobDetailWithMetadata
                {
                    Job = serializedJob
                };
                return Ok(response);
            }
            catch (Exception ex)
            {
                return InternalError(logger, ex, "getting job by ID");
            }
        }

        /// <summary>
        /// Gets multiple jobs by their IDs in a single batch request.
        /// Returns job summaries containing essential information such as Title, Id, URL, Team, and Location.
        /// Jobs that don't exist or are not found will be silently skipped from the results.
        /// </summary>
        /// <param name="request">Request containing list of job IDs (max: 50)</param>
        /// <param name="acceptLanguage">Optional culture code (e.g., en-US, es, fr) from Accept-Language header</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>List of job summaries</returns>
        /// <response code="200">Returns the list of jobs</response>
        /// <response code="400">Invalid request parameters</response>
        /// <response code="500">Internal server error occurred</response>
        [HttpPost("batch")]
        [ProducesResponseType(typeof(JobBatchResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetJobsBatch(
            [FromBody] JobBatchRequest request,
            [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // 1. Set culture
                var culture = DefaultLanguageService.SetCultureOrDefault(acceptLanguage);

                // 2. Validate request
                if (request.JobIds == null || request.JobIds.Count == 0)
                {
                    return BadRequest(new { message = "At least one job ID is required" });
                }

                if (request.JobIds.Count > 50)
                {
                    return BadRequest(new { message = "Maximum of 50 job IDs allowed per request" });
                }

                // 3. Remove any duplicate IDs
                var uniqueJobIds = request.JobIds.Distinct().ToList();

                // 4. Fetch jobs from Azure Search using GetMultipleVacanciesByIdAsync
                // This method returns an IAsyncEnumerable, silently skipping jobs that don't exist
                var jobs = await azureSearchService
                    .GetMultipleVacanciesByIdAsync<AzureJobResult>(uniqueJobIds, cancellationToken: cancellationToken)
                    .ToListAsync(cancellationToken);

                jobResultLocalizer.ApplyAll(jobs, culture);

                // 5. Map to JobResult using JobSummaryDisplayConfig
                var jobResults = jobs
                    .Select(job => JobResult.FromAzureJobResult(job, culture, JobSummaryDisplayConfig))
                    .ToList();

                // 6. Build response
                var response = new JobBatchResponse
                {
                    TotalCount = jobResults.Count,
                    Jobs = jobResults
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return InternalError(logger, ex, "batch job retrieval");
            }
        }

        /// <summary>
        /// Gets all job display metadata and filter configurations in a single request.
        /// This endpoint provides all the metadata needed by the frontend to render:
        /// - Job search result cards
        /// - Recommended job cards
        /// - Saved job cards
        /// - Recently viewed job cards
        /// - Job detail page masthead
        /// - Filter UI with all available filter values and hierarchical mappings
        ///
        /// Designed for Next.js static params/ISR - frontend can fetch once at build time
        /// or cache this data for reuse across all job-related pages.
        /// </summary>
        /// <param name="acceptLanguage">Optional culture code (e.g., en-US, es, fr) from Accept-Language header</param>
        /// <param name="useCache">Whether to use cached facet results for filter counts (default: true). Set to false to bypass cache.</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Complete job metadata including all display configurations and filters</returns>
        /// <response code="200">Returns all job display metadata and filters</response>
        /// <response code="500">Internal server error occurred</response>
        [HttpGet("metadata")]
        [ProducesResponseType(typeof(JobMetadataResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetJobMetadata(
            [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null,
            [FromQuery] bool useCache = true,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Set culture from Accept-Language header or use default
                var culture = DefaultLanguageService.SetCultureOrDefault(acceptLanguage);

                // Get filter metadata from lookup service (always needed for complete list)
                var lookups = jobBoardDataService.GetJobSearchLookUps(JobSearchCriteria.Empty, culture);

                // Build filters response (with or without facet counts)
                JobFiltersResponse filtersResponse;
                if (azureSearchConfig.Value.UseFacetsForFilters && jobFacetService != null)
                {
                    // Hybrid approach: Get facets and merge with lookups
                    var facets = await jobFacetService.GetJobFacetsAsync(filter: null, culture: culture, useCache: useCache, cancellationToken: cancellationToken);
                    filtersResponse = JobFiltersResponse.FromJobSearchFacets(lookups, facets);
                }
                else
                {
                    // Legacy approach: Use lookups only (no counts)
                    filtersResponse = JobFiltersResponse.FromJobSearchLookUps(lookups);
                }

                // Build response with all display configurations
                var response = new JobMetadataResponse
                {
                    SearchResults = SearchResultDisplayConfig,
                    RecommendedJobs = JobSummaryDisplayConfig,
                    SavedJobs = JobSummaryDisplayConfig,
                    RecentlyViewed = JobSummaryDisplayConfig,
                    JobDetail = JobDetailDisplayConfig,
                    Filters = filtersResponse
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return InternalError(logger, ex, "job metadata retrieval");
            }
        }

        /// <summary>
        /// Returns every job in the Azure Search index with a geo/map-optimised field projection.
        /// Only job title, all URLs, team, location display, posted date, and full location details
        /// (including lat/lng) are retrieved per job. Results are cached for 5 minutes.
        /// </summary>
        /// <remarks>
        /// This is an expensive operation — it streams the full index. Only the fields required
        /// for map rendering are projected; no description, salary, or contract data is fetched.
        /// Use /jobs/search for general-purpose job listing.
        /// </remarks>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>All jobs with geo-optimised slim fields</returns>
        /// <response code="200">Returns all jobs</response>
        /// <response code="500">Internal server error occurred</response>
        [HttpGet("geo")]
        [ProducesResponseType(typeof(AllJobsGeoResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllJobsGeo(CancellationToken cancellationToken = default)
        {
            try
            {
                var options = new AzureSearchDocuments.SearchOptions();

                // Project only the fields needed — keeps the payload and transfer cost minimal
                foreach (var field in AllJobsGeoSelectFields)
                {
                    options.Select.Add(field);
                }

                var jobs = await azureSearchService.GetAllJobsAsync<AzureJobResult>(options, cancellationToken: cancellationToken);

                return Ok(new AllJobsGeoResponse
                {
                    TotalCount = jobs.Count,
                    Jobs = jobs.Select(AllJobsGeoItem.FromAzureJobResult).ToList()
                });
            }
            catch (Exception ex)
            {
                return InternalError(logger, ex, "get all jobs geo");
            }
        }

        /// <summary>
        /// Returns every job in the Azure Search index with a sitemap-optimised field projection.
        /// Only the job id and its URLs (the resolved default URL plus all culture-keyed URLs) are
        /// retrieved per job — nothing else is needed to build a sitemap.
        /// </summary>
        /// <remarks>
        /// This is an expensive operation — it streams the full index. Only the fields required
        /// for sitemap generation are projected. Use /jobs/search for general-purpose job listing.
        /// </remarks>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>All jobs with sitemap-optimised slim fields</returns>
        /// <response code="200">Returns all jobs</response>
        /// <response code="500">Internal server error occurred</response>
        [HttpGet("sitemap")]
        [ProducesResponseType(typeof(AllJobsSitemapResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllJobsSitemap(CancellationToken cancellationToken = default)
        {
            try
            {
                var options = new AzureSearchDocuments.SearchOptions();

                // Project only the fields needed — keeps the payload and transfer cost minimal
                foreach (var field in AllJobsSitemapSelectFields)
                {
                    options.Select.Add(field);
                }

                var jobs = await azureSearchService.GetAllJobsAsync<AzureJobResult>(options, cancellationToken: cancellationToken);

                return Ok(new AllJobsSitemapResponse
                {
                    TotalCount = jobs.Count,
                    Jobs = jobs.Select(AllJobsSitemapItem.FromAzureJobResult).ToList()
                });
            }
            catch (Exception ex)
            {
                return InternalError(logger, ex, "get all jobs sitemap");
            }
        }
    }
}
