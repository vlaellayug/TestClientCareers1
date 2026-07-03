using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using Ph.JobsBoard.Services;
using Ph.Modules;
using Ph.Modules.Locations;
using Ph.Modules.Teams;
using Umbraco.Cms.Core.Web;

namespace Ph.ContentApi.Controllers.JobCount
{
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.JobCount)]
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("jobcount")]
    public class JobCountApiController : ApiControllerBase
    {
        private readonly JobCategoryService jobCategoryService;
        private readonly IUmbracoContextAccessor umbracoContextAccessor;
        private readonly ILogger<JobCountApiController> logger;

        public JobCountApiController(
            IHttpContextAccessor httpContextAccessor,
            IUmbracoContextAccessor umbracoContextAccessor,
            JobCategoryService jobCategoryService,
            ILogger<JobCountApiController> logger)
            : base(httpContextAccessor)
        {
            this.umbracoContextAccessor = umbracoContextAccessor;
            this.jobCategoryService = jobCategoryService;
            this.logger = logger;
        }

        /// <summary>
        /// Retrieves the number of jobs available for each specified location.
        /// </summary>
        /// <param name="ids">A comma-separated list of Umbraco content node IDs representing location detail pages.</param>
        /// <returns>A <see cref="JobCountApiResponse"/> containing a list of location IDs and their corresponding job counts.</returns>
        [HttpGet("locations")]
        [ProducesResponseType(typeof(JobCountApiResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> HandleLocationsJobCountAsync([FromQuery(Name = "id")] HashSet<Guid> ids)
        {
            return await HandleJobCountAsync<Location>(ids);
        }

        /// <summary>
        /// Retrieves the number of jobs available for each specified teams.
        /// </summary>
        /// <param name="ids">A comma-separated list of Umbraco content node IDs representing teams detail pages.</param>
        /// <returns>A <see cref="JobCountApiResponse"/> containing a list of team IDs and their corresponding job counts.</returns>
        [HttpGet("teams")]
        [ProducesResponseType(typeof(JobCountApiResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> HandleTeamsJobCountAsync([FromQuery(Name = "id")] HashSet<Guid> ids)
        {
            return await HandleJobCountAsync<Team>(ids);
        }

        /// <summary>
        /// Generic method for retrieving job counts for a given set of Umbraco content nodes of type T.
        /// </summary>
        /// <typeparam name="T">The content type (e.g., Location, Team) to filter for.</typeparam>
        /// <param name="ids">A comma-separated list of Umbraco content node IDs.</param>
        /// <returns>A JobCountApiResponse containing the job counts.</returns>
        private async Task<IActionResult> HandleJobCountAsync<T>(HashSet<Guid> ids) where T : JobCategoriesBase
        {
            try
            {
                if (ids == null || ids.Count == 0)
                {
                    return BadRequest(new { code = "INVALID_REQUEST", message = "At least one ID must be provided" });
                }

                if (ids.Count > MaxCollectionSize)
                {
                    return BadRequest(new { code = "INVALID_REQUEST", message = $"Maximum {MaxCollectionSize} IDs allowed per request" });
                }

                if (!umbracoContextAccessor.TryGetUmbracoContext(out var umbracoContext))
                {
                    return BadRequest(new { code = "CONTEXT_ERROR", message = "Umbraco context is not available" });
                }

                var tasks = ids.Select(async id =>
                {
                    var content = umbracoContext.Content?.GetById(id);
                    if (content is T typedContent)
                    {
                        var jobCount = await jobCategoryService.GetJobCount(typedContent);
                        return new JobCountItem
                        {
                            Id = id,
                            Name = content.Name,
                            Count = jobCount
                        };
                    }

                    return null;
                });

                var items = (await Task.WhenAll(tasks)).WhereNotNull().ToList();

                var response = new JobCountApiResponse
                {
                    Items = items ?? []
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return InternalError(this.logger, ex, "job count retrieval");
            }
        }
    }

}
