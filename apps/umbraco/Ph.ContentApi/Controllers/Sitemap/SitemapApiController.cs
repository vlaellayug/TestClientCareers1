using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

namespace Ph.ContentApi.Controllers.Sitemap
{
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Sitemap)]
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("sitemap")]
    public class SitemapApiController : ApiControllerBase
    {
        private readonly IUmbracoContextFactory umbracoContextFactory;
        private readonly IDefaultLanguageService defaultLanguageService;

        public SitemapApiController(IHttpContextAccessor httpContextAccessor, IUmbracoContextFactory umbracoContextFactory, IDefaultLanguageService defaultLanguageService)
            : base(httpContextAccessor)
        {
            this.umbracoContextFactory = umbracoContextFactory;
            this.defaultLanguageService = defaultLanguageService;
        }


        /// <summary>
        /// Gets the hierarchical sitemap of the website.
        /// </summary>
        /// <param name="acceptLanguage">The optional accept language header</param>
        /// <returns></returns>
        [HttpGet("items")]
        [ProducesResponseType(typeof(SitemapResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetSitemap([FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null)
        {
            using (var umbContext = this.umbracoContextFactory.EnsureUmbracoContext())
            {
                var culture = defaultLanguageService.SetCultureOrDefault(acceptLanguage);
                var rootNodes = GetAllContentAtRoot(umbContext);

                var response = new SitemapResponse();
                RecurseUmbracoNodes(response.Items, rootNodes, new Uri(Request.GetBaseUrl()), umbContext.UmbracoContext, culture);

                return Ok(response);
            }
        }

        private static IPublishedContent[] GetAllContentAtRoot(UmbracoContextReference umbContext)
        {
            return umbContext.UmbracoContext.Content?.GetAtRoot()?.Where(x => x.IsInSiteMap()).ToArray() ?? [];
        }

        protected static int RecurseUmbracoNodes(List<SitemapItem> items, IEnumerable<IPublishedContent> nodes, Uri baseUrl, IUmbracoContext umbracoContext, string culture)
        {
            int cnt = 0;

            foreach (IPublishedContent n in nodes)
            {
                if (n.IsInSiteMap() && n.IsIndexable())
                {
                    string url;

                    if (!string.IsNullOrEmpty(culture))
                    {
                        url = n.Url(culture, UrlMode.Relative);
                    }
                    else
                    {
                        url = n.Url(mode: UrlMode.Relative);
                    }

                    if (IsValidUrl(url))
                    {
                        url = new Uri(baseUrl, url).ToString();

                        items.Add(new SitemapItem { LastModified = n.UpdateDate, Url = url });
                        cnt++;
                    }
                }

                // Check if the node has any child nodes and, if it has, recurse them
                if (n.Children != null)
                {
                    cnt += RecurseUmbracoNodes(items, n.ChildrenForAllCultures ?? [], baseUrl, umbracoContext, culture);
                }
            }

            return cnt;
        }

        protected static bool IsValidUrl(string url) => !string.IsNullOrEmpty(url) && url != "#";
    }
}
