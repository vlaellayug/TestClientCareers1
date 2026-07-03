using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.BasePackage.Services;
using Ph.ContentApi.Auth.Services;
using Ph.ContentApi.Contracts.Controllers;
using Ph.ContentApi.Services;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Ph.ContentApi.Controllers
{
    /// <summary>
    /// Enhanced base controller for content-related controllers with common dependencies.
    /// Provides shared services and helper methods commonly used across content API controllers.
    /// </summary>
    public abstract class ContentApiControllerBase : ApiControllerBase
    {
        protected readonly IContentJsonSerializationService ContentJsonSerializationService;
        protected readonly IDefaultLanguageService DefaultLanguageService;
        private readonly IUmbracoContextFactory? umbracoContextFactory;
        private readonly IPublishedRouter? publishedRouter;
        private readonly IPublicAccessService publicAccessService;
        private readonly IPublishedUrlProvider publishedUrlProvider;

        protected ContentApiControllerBase(
            IHttpContextAccessor httpContextAccessor,
            IContentJsonSerializationService contentJsonSerializationService,
            IDefaultLanguageService defaultLanguageService,
            IPublicAccessService publicAccessService,
            IPublishedUrlProvider publishedUrlProvider,
            IUmbracoContextFactory? umbracoContextFactory = null,
            IPublishedRouter? publishedRouter = null)
            : base(httpContextAccessor)
        {
            this.ContentJsonSerializationService = contentJsonSerializationService;
            this.DefaultLanguageService = defaultLanguageService;
            this.publicAccessService = publicAccessService;
            this.publishedUrlProvider = publishedUrlProvider;
            this.umbracoContextFactory = umbracoContextFactory;
            this.publishedRouter = publishedRouter;
        }

        /// <summary>
        /// Sets the current PublishedContent in the UmbracoContext.
        /// This is useful for controllers that need to set context for content rendering.
        /// </summary>
        /// <param name="content">The content to set as current.</param>
        /// <exception cref="InvalidOperationException">Thrown when required dependencies are not provided.</exception>
        protected async Task SetCurrentPublishedContent(IPublishedContent content)
        {
            if (umbracoContextFactory == null || publishedRouter == null)
            {
                throw new InvalidOperationException(
                    "SetCurrentPublishedContent requires IUmbracoContextFactory and IPublishedRouter dependencies. " +
                    "Ensure these are provided to the constructor.");
            }

            using var umbContext = this.umbracoContextFactory.EnsureUmbracoContext();

            var uri = new Uri($"{Request.Scheme}://{Request.Host}{Request.Path}{Request.QueryString}");
            var publishedRequestBuilder = await this.publishedRouter.CreateRequestAsync(uri);
            publishedRequestBuilder.SetPublishedContent(content);

            var newPublishedRequest = publishedRequestBuilder.Build();
            umbContext.UmbracoContext.PublishedRequest = newPublishedRequest;
        }

        /// <summary>
        /// Check if the current member has access to the specified content.
        /// Returns an appropriate error response if access is denied.
        /// </summary>
        /// <param name="content">The content to check access for.</param>
        /// <param name="memberAccessService">The member access service.</param>
        /// <returns>An error IActionResult if access denied, null if access granted.</returns>
        /// <remarks>
        /// We return explicit <see cref="ObjectResult"/>s with concrete status
        /// codes rather than <see cref="ForbidResult"/> / <see cref="UnauthorizedResult"/>.
        /// Those two delegate to <see cref="Microsoft.AspNetCore.Authentication.IAuthenticationService"/>
        /// which, under Umbraco's cookie-auth pipeline, can end up issuing a
        /// 302 redirect to an access-denied page and bottoming out at IIS 404,
        /// hiding the real denial behind a misleading "not found".
        /// When the content is protected, the response body carries a
        /// <c>redirectPath</c> field with the URL of the configured Login Page
        /// (for 401) or Error Page (for 403) so a headless frontend can redirect.
        /// </remarks>
        protected async Task<IActionResult?> HandleMemberAccessAsync(
            IPublishedContent content,
            IContentApiMemberAccessService memberAccessService)
        {
            PublicAccessStatus status = await memberAccessService.MemberHasAccessToAsync(content);
            if (status == PublicAccessStatus.AccessAccepted)
            {
                return null;
            }

            var redirectPath = ResolveRedirectPath(content, status, this.publicAccessService, this.publishedUrlProvider);
            return BuildAccessProblem(status, redirectPath);
        }

        /// <summary>
        /// Resolves the URL of the configured Login Page (for <see cref="PublicAccessStatus.NotLoggedIn"/>)
        /// or Error Page (for all other denied statuses) for the protection entry that covers
        /// <paramref name="content"/>. Returns null when no entry exists, the configured node id
        /// is invalid, or the node cannot be resolved to a non-empty URL.
        /// </summary>
        internal static string? ResolveRedirectPath(
            IPublishedContent content,
            PublicAccessStatus status,
            IPublicAccessService publicAccessService,
            IPublishedUrlProvider publishedUrlProvider)
        {
            PublicAccessEntry? entry = publicAccessService.GetEntryForContent(content.Path);
            if (entry is null)
            {
                return null;
            }

            int targetNodeId = status == PublicAccessStatus.NotLoggedIn
                ? entry.LoginNodeId
                : entry.NoAccessNodeId;

            if (targetNodeId <= 0)
            {
                return null;
            }

            // Culture is null so IPublishedUrlProvider uses the current request culture
            // (set by the existing Accept-Language localization filter).
            var url = publishedUrlProvider.GetUrl(targetNodeId, UrlMode.Default, culture: null);
            if (string.IsNullOrEmpty(url) || url == "#")
            {
                return null;
            }

            return url;
        }

        /// <summary>
        /// Builds the denied-access <see cref="ObjectResult"/> for a given <see cref="PublicAccessStatus"/>,
        /// optionally including <paramref name="redirectPath"/> in the response body.
        /// </summary>
        internal static ObjectResult BuildAccessProblem(PublicAccessStatus status, string? redirectPath)
            => status switch
            {
                // RFC 7235: 401 means "you need to authenticate". Anonymous callers hitting protected content.
                PublicAccessStatus.NotLoggedIn => AccessProblem(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED",
                    "This content is protected. Sign in to view it.", redirectPath),

                // RFC 7231: 403 means "we know who you are but you can't have this." Authenticated members
                // who fail the rule check, aren't yet approved, or are locked out all live here.
                PublicAccessStatus.AccessDenied => AccessProblem(StatusCodes.Status403Forbidden, "ACCESS_DENIED",
                    "Your account doesn't have access to this content.", redirectPath),
                PublicAccessStatus.NotApproved => AccessProblem(StatusCodes.Status403Forbidden, "ACCOUNT_NOT_APPROVED",
                    "Your account is awaiting administrator approval.", redirectPath),
                PublicAccessStatus.LockedOut => AccessProblem(StatusCodes.Status403Forbidden, "ACCOUNT_LOCKED",
                    "Your account is locked. Contact an administrator to unlock it.", redirectPath),

                _ => AccessProblem(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED",
                    "This content is protected. Sign in to view it.", redirectPath)
            };

        private static ObjectResult AccessProblem(int statusCode, string code, string message, string? redirectPath)
            => new(redirectPath is null
                    ? (object)new { code, message }
                    : new { code, message, redirectPath })
            { StatusCode = statusCode };

        /// <summary>
        /// Check if the current member has access to all specified content items.
        /// Returns an error on first denied item (fail-fast).
        /// </summary>
        /// <param name="contentItems">The content items to check.</param>
        /// <param name="memberAccessService">The member access service.</param>
        /// <returns>An error IActionResult if any access denied, null if all access granted.</returns>
        protected async Task<IActionResult?> HandleMemberAccessAsync(
            IEnumerable<IPublishedContent> contentItems,
            IContentApiMemberAccessService memberAccessService)
        {
            foreach (var content in contentItems)
            {
                var result = await HandleMemberAccessAsync(content, memberAccessService);
                if (result is not null)
                {
                    return result;
                }
            }

            return null;
        }

        /// <summary>
        /// Filter a collection of content items to only those accessible by the current member.
        /// Used by Query and Search endpoints to silently exclude protected content.
        /// </summary>
        /// <param name="contents">The content items to filter.</param>
        /// <param name="memberAccessService">The member access service.</param>
        /// <returns>List of accessible content items.</returns>
        protected async Task<List<IPublishedContent>> FilterByMemberAccessAsync(
            IEnumerable<IPublishedContent> contents,
            IContentApiMemberAccessService memberAccessService)
        {
            return await memberAccessService.FilterAccessibleContentAsync(contents);
        }
    }
}
