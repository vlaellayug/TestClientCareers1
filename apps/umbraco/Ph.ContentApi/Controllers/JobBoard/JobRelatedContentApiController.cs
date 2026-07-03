using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Services;
using Ph.JobsBoard.Api.Models;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Blog;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Controllers.JobBoard
{
    /// <summary>
    /// OBSOLETE: This controller is deprecated. Use GET /umbraco/hd/api/v1/jobs/{id} instead.
    ///
    /// The JobSearchApiController.GetJob() endpoint now returns all related content:
    /// - Related teams via 'relatedTeams' property
    /// - Related locations via 'relatedLocations' and 'relatedCountries' properties
    /// - Related blog posts via 'contentBlocks' containing BlogPostsBlock (when configured with autoRelate: true)
    ///
    /// The new endpoint provides:
    /// - Single API call instead of two separate calls
    /// - Complete job details including description, salary, and all metadata
    /// - Better caching and performance
    /// - Automatic culture-specific content support
    /// </summary>
    [Obsolete("This endpoint is deprecated. Use GET /umbraco/hd/api/v1/jobs/{id} instead, which returns related teams, locations, and blog posts via the job detail response.")]
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.JobBoard)]
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("relatedcontent")]
    public class JobRelatedContentApiController : ApiControllerBase
    {
        private readonly ICachedJobService cachedJobService;
        private readonly IJobBoardSiteService siteService;
        private readonly IContentJsonSerializationService contentJsonSerializationService;
        private readonly IDefaultLanguageService defaultLanguageService;
        private readonly BlogService blogService;

        public JobRelatedContentApiController(IHttpContextAccessor httpContextAccessor, ICachedJobService cachedJobService, IJobBoardSiteService siteService,
            IContentJsonSerializationService contentJsonSerializationService, IDefaultLanguageService defaultLanguageService, BlogService blogService)
            : base(httpContextAccessor)
        {
            this.cachedJobService = cachedJobService;
            this.siteService = siteService;
            this.contentJsonSerializationService = contentJsonSerializationService;
            this.defaultLanguageService = defaultLanguageService;
            this.blogService = blogService;
        }

        /// <summary>
        /// OBSOLETE: Returns the related teams and locations for a given job ID.
        /// Use GET /umbraco/hd/api/v1/jobs/{id} instead.
        /// </summary>
        /// <param name="id">The job identifier</param>
        /// <param name="acceptLanguage">Optional culture code from Accept-Language header</param>
        /// <returns>Related teams, locations, and blog posts</returns>
        [Obsolete("Use GET /umbraco/hd/api/v1/jobs/{id} instead.")]
        [ProducesResponseType(typeof(JobRelatedContentResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [HttpGet]
        public async Task<IActionResult> GetRelatedContent([FromQuery] string id, [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null)
        {
            var culture = defaultLanguageService.SetCultureOrDefault(acceptLanguage);

            var jobDetail = this.siteService.GetJobDetailPage();

            if (jobDetail == null)
            {
                return NotFound(new { message = $"Job detail page not found" });
            }

            var job = await cachedJobService.GetJobById(jobDetail, id, Request, culture, relatedJobs: false);

            if (job == null)
            {
                return NotFound(new { message = $"Job with ID '{id}' not found" });
            }

            var teams = await SerializeContentItemsAsync(job.TeamPageMap.Select(x => x.Value).WhereNotNull());
            var subTeams = await SerializeContentItemsAsync(job.SubTeamPageMap.Select(x => x.Value).WhereNotNull());
            var locations = await SerializeContentItemsAsync(
                job.LocationPageMap.Select(x => x.Value).WhereNotNull()
                    .Concat(job.CountryPageMap.Select(x => x.Value).WhereNotNull()));
            var blogPosts = await GetRelatedBlogPostsAsync(job, culture);

            var response = new JobRelatedContentResponse
            {
                Teams = teams,
                SubTeams = subTeams,
                Locations = locations,
                BlogPosts = blogPosts
            };

            return Ok(response);
        }

        private async Task<IEnumerable<ApiContent>> SerializeContentItemsAsync(IEnumerable<IPublishedContent> items)
        {
            var results = new List<ApiContent>();
            foreach (var item in items)
            {
                var model = await this.contentJsonSerializationService.SerializeToModelAsync(item);
                results.Add(model);
            }
            return results;
        }

        private async Task<IEnumerable<ApiContent>> GetRelatedBlogPostsAsync(JobDetail job, string? culture)
        {
            var locationIds = job.LocationPageMap.Values.WhereNotNull().Select(x => x.Id);
            var teamIds = job.TeamPageMap.Values.WhereNotNull().Select(x => x.Id);

            var posts = blogService.GetRelatedPosts(teamIds, locationIds, culture);
            return await SerializeContentItemsAsync(posts);
        }
    }
}
