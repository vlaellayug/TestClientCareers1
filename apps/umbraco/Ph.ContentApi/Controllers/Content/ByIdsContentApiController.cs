using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Services;
using Ph.ContentApi.Auth.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Services;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Ph.ContentApi.Controllers.Content
{
    /// <summary>
    /// Controller for retrieving content by IDs.
    /// </summary>
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("content")]
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Content)]
    public class ByIdsContentApiController : ContentApiControllerBase
    {
        private readonly IUmbracoContextFactory umbracoContextFactory;
        private readonly IContentApiMemberAccessService memberAccessService;
        private readonly ILogger<ByIdsContentApiController> logger;

        /// <summary>
        /// Initializes a new instance of the ByIdsContentApiController.
        /// </summary>
        public ByIdsContentApiController(
            IHttpContextAccessor httpContextAccessor,
            IContentJsonSerializationService contentJsonSerializationService,
            IDefaultLanguageService defaultLanguageService,
            IUmbracoContextFactory umbracoContextFactory,
            IContentApiMemberAccessService memberAccessService,
            ILogger<ByIdsContentApiController> logger,
            IPublicAccessService publicAccessService,
            IPublishedUrlProvider publishedUrlProvider)
            : base(httpContextAccessor, contentJsonSerializationService, defaultLanguageService, publicAccessService, publishedUrlProvider)
        {
            this.umbracoContextFactory = umbracoContextFactory;
            this.memberAccessService = memberAccessService;
            this.logger = logger;
        }

        /// <summary>
        /// Gets content by IDs.
        /// GET /umbraco/hd/api/v1/content/items
        /// </summary>
        /// <param name="ids">The content IDs to retrieve</param>
        /// <param name="acceptLanguage">Accept-Language header for culture selection</param>
        /// <returns>Collection of content items</returns>
        [HttpGet("items")]
        [ProducesResponseType(typeof(IEnumerable<ApiContent>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetByIds([FromQuery(Name = "id")] HashSet<Guid> ids, [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null)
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

                using (var umbContext = this.umbracoContextFactory.EnsureUmbracoContext())
                {
                    this.DefaultLanguageService.SetCultureOrDefault(acceptLanguage);

                    var contents = ids
                        .Select(id => umbContext.UmbracoContext.Content?.GetById(id))
                        .WhereNotNull()
                        .ToList();

                    // Check member access to all content items
                    var accessResult = await HandleMemberAccessAsync(contents, memberAccessService);
                    if (accessResult is not null)
                    {
                        return accessResult;
                    }

                    var contentItems = new List<ApiContent>();
                    foreach (var content in contents)
                    {
                        var model = await ContentJsonSerializationService.SerializeToModelAsync(content);
                        contentItems.Add(model);
                    }

                    if (contentItems.Count == 0)
                    {
                        return NotFound(new { code = "NOT_FOUND", message = "No content found for the provided IDs" });
                    }

                    return Ok(contentItems);
                }
            }
            catch (Exception ex)
            {
                return InternalError(this.logger, ex, "content retrieval by IDs");
            }
        }
    }
}
