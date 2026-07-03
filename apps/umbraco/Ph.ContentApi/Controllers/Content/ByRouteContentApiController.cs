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
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Ph.ContentApi.Controllers.Content
{
    /// <summary>
    /// Controller for retrieving content by URL path with support for preview mode.
    /// </summary>
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("content")]
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Content)]
    public class ByRouteContentApiController : ContentApiControllerBase
    {
        private readonly IRequestRoutingService requestRoutingService;
        private readonly IPublishedSnapshotAccessor publishedSnapshotAccessor;
        private readonly IPublishedRouter publishedRouter;
        private readonly IUmbracoContextFactory umbracoContextFactory;
        private readonly IContentApiMemberAccessService memberAccessService;
        private readonly ILogger<ByRouteContentApiController> logger;

        /// <summary>
        /// Initializes a new instance of the ByRouteContentApiController.
        /// </summary>
        public ByRouteContentApiController(
            IHttpContextAccessor httpContextAccessor,
            IContentJsonSerializationService contentJsonSerializationService,
            IDefaultLanguageService defaultLanguageService,
            IRequestRoutingService requestRoutingService,
            IPublishedSnapshotAccessor publishedSnapshotAccessor,
            IUmbracoContextAccessor umbracoContextAccessor,
            ILogger<ByRouteContentApiController> logger,
            IPublishedRouter publishedRouter,
            IUmbracoContextFactory umbracoContextFactory,
            IContentApiMemberAccessService memberAccessService,
            IPublicAccessService publicAccessService,
            IPublishedUrlProvider publishedUrlProvider)
            : base(httpContextAccessor, contentJsonSerializationService, defaultLanguageService, publicAccessService, publishedUrlProvider, umbracoContextFactory, publishedRouter)
        {
            this.requestRoutingService = requestRoutingService;
            this.publishedSnapshotAccessor = publishedSnapshotAccessor;
            this.publishedRouter = publishedRouter;
            this.umbracoContextFactory = umbracoContextFactory;
            this.memberAccessService = memberAccessService;
            this.logger = logger;
        }

        /// <summary>
        /// Gets content by URL path.
        /// GET /umbraco/hd/api/v1/content/item/{*path}
        /// </summary>
        /// <param name="path">The content path (e.g., "blog/my-post")</param>
        /// <param name="acceptLanguage">The language culture</param>
        /// <returns>Transformed content model</returns>
        /// <remarks>
        /// Include "Preview: true" header to get preview/unpublished content instead of published content.
        /// </remarks>
        [HttpGet("item/{*path}")]
        [ProducesResponseType(typeof(ApiContent), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ByRoute(string path = "", [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null)
        {
            try
            {
                path = DecodePath(path);
                path = path.Length == 0 ? "/" : path;

                var culture = DefaultLanguageService.SetCultureOrDefault(acceptLanguage);

                var isPreview = string.Equals(GetHeaderValue("Preview"), "true", StringComparison.OrdinalIgnoreCase);

                // Find content by path - use preview content if requested
                var content = GetContentByPath(path, culture, isPreview);

                if (content == null)
                {
                    return NotFound(new { code = "NOT_FOUND", message = "Content not found" });
                }

                // Check member access to protected content
                var accessResult = await HandleMemberAccessAsync(content, memberAccessService);
                if (accessResult is not null)
                {
                    return accessResult;
                }

                await SetCurrentPublishedContent(content);

                var json = await ContentJsonSerializationService.SerializeToJsonAsync(content);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                return InternalError(this.logger, ex, "content retrieval by route");
            }
        }

        /// <summary>
        /// Gets content by path, supporting both published and preview modes.
        /// </summary>
        /// <param name="path">The content path.</param>
        /// <param name="culture">The culture code.</param>
        /// <param name="isPreview">Whether to get preview content.</param>
        /// <returns>The published content or null if not found.</returns>
        private IPublishedContent? GetContentByPath(string path, string? culture, bool isPreview)
        {
            //var cleanPath = path.EnsureStartsWith("/").TrimEnd('/');

            // Todo: Do not use requestRoutingService
            var contentRoute = this.requestRoutingService.GetContentRoute(path);

            var contentCache = GetContentCache();
            IPublishedContent? contentItem = contentCache?.GetByRoute(isPreview, contentRoute);

            return contentItem;
        }

        private IPublishedContentCache? GetContentCache() =>
                this.publishedSnapshotAccessor.TryGetPublishedSnapshot(out IPublishedSnapshot? publishedSnapshot)
                  ? publishedSnapshot?.Content
                  : null;
    }
}
