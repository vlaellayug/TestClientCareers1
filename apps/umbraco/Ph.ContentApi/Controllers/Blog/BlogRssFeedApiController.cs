using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using Ph.Modules.Blog;
using Ph.Modules.Rss;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Controllers.Blog
{
    /// <summary>
    /// API Controller for rendering an RSS feed of blog posts
    /// </summary>
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Blog)]
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("blogrss")]
    public class BlogRssFeedApiController : ApiControllerBase
    {
        private readonly BlogService blogService;
        private readonly ISiteService siteService;
        private readonly IDefaultLanguageService defaultLanguageService;
        private readonly ILogger<BlogRssFeedApiController> logger;

        public BlogRssFeedApiController(
            IHttpContextAccessor httpContextAccessor,
            BlogService blogService,
            ISiteService siteService,
            IVariationContextAccessor variationContextAccessor,
            IDefaultLanguageService defaultLanguageService,
            ILogger<BlogRssFeedApiController> logger) : base(httpContextAccessor)
        {
            this.blogService = blogService ?? throw new ArgumentNullException(nameof(blogService));
            this.siteService = siteService ?? throw new ArgumentNullException(nameof(siteService));
            this.defaultLanguageService = defaultLanguageService;
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Returns the RSS feed XML
        /// </summary>
        /// <param name="maxItems">Maximum number of items to include in the feed. Defaults to 50.</param>
        /// <remarks>
        /// Returns an RSS 2.0 feed of blog posts ordered by display date (most recent first)
        /// Caches the response for 1800 seconds (30 minutes)
        /// </remarks>
        [HttpGet]
        [ResponseCache(Duration = 1800, Location = ResponseCacheLocation.Any, NoStore = false)]
        public IActionResult Get([FromQuery] int maxItems = 50, [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null)
        {
            var culture = this.defaultLanguageService.SetCultureOrDefault(acceptLanguage);

            var node = siteService.GetBlogRssFeedPage();

            if (node == null)
            {
                return NotFound("BlogRssFeed page not found");
            }

            var baseUrl = UriHelper.GetBaseUriForSite(HttpContext);

            var blogNode = node.Ancestor<BlogListing>();

            var feed = new RssFeed(node);

            var blogNodes = this.blogService.GetAllPosts().OrderByDescending(x => x.DisplayDate);

            if (blogNodes != null && blogNodes.Any())
            {
                var posts = blogNodes.Take(maxItems).ToList();

                var items = new List<RssItem>(posts.Count);

                foreach (var post in posts)
                {
                    var item = new RssItem
                    {
                        Title = post.Heading.StripTags(),
                        Description = post.Summary?.ToString() ?? string.Empty,
                        Link = post.UrlAbsolute(),
                        PubDate = post.DisplayDate,
                        Guid = node.Key.ToString(),
                    };

                    string contentEncoded = post.ContentBlocks.FirstOrDefault(x => x.Content.ContentType.Alias == "blogTextBlock")?.Content.Value<string>(PhConstants.Content.IntroText) ?? string.Empty;
                    item.ContentEncoded = StringHelper.ReplaceRelativeLinksWithAbsolute(contentEncoded, baseUrl);

                    items.Add(item);
                }

                feed.Items = items;
            }

            string xml = feed.ToXmlDocument().ToString();

            return Content(xml, "text/xml");
        }
    }
}
