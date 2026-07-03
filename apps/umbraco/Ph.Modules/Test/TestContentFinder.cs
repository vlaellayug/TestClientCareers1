using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Extensions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;

namespace Ph.Modules.Test
{
    /// <summary>
    /// Content finder for the test template, which intercepts /test/ requests only on local
    /// </summary>
    /// <remarks>
    /// Docs: https://our.umbraco.com/Documentation/Reference/Routing/Request-Pipeline/IContentFinder
    /// </remarks>
    public sealed class TestContentFinder : IContentFinder
    {
        private readonly IUmbracoContextAccessor umbracoContextAccessor;
        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly ISiteService siteService;
        private readonly IShortStringHelper shortStringHelper;
        private readonly IPublishedValueFallback publishedValueFallback;

        public TestContentFinder(IHttpContextAccessor httpContextAccessor, ISiteService siteService, IUmbracoContextAccessor umbracoContextAccessor, IShortStringHelper shortStringHelper, IPublishedValueFallback publishedValueFallback)
        {
            this.httpContextAccessor = httpContextAccessor;
            this.siteService = siteService;
            this.umbracoContextAccessor = umbracoContextAccessor;
            this.shortStringHelper = shortStringHelper;
            this.publishedValueFallback = publishedValueFallback;
        }

        public Task<bool> TryFindContent(IPublishedRequestBuilder request)
        {
            if (httpContextAccessor.HttpContext?.Request != null && !httpContextAccessor.HttpContext.Request.IsLocalNotFrontDoor())
            {
                return Task.FromResult(false);
            }

            // handle all requests beginning /test/
            var path = request.Uri.GetAbsolutePathDecoded();

            if (path != "/test" && !path.StartsWith("/test/"))
            {
                return Task.FromResult(false); // not found
            }

            if (!umbracoContextAccessor.TryGetUmbracoContext(out var _))
            {
                return Task.FromResult(false);
            }

            var content = siteService.GetSiteSettings(); // use siteSettings to populate as requires some content

            if (content == null)
            {
                return Task.FromResult(false); // not found
            }

            request.SetPublishedContent(new TestModel(content, publishedValueFallback));

            request.SetTemplate(new Template(shortStringHelper, "Test", "test"));

            return Task.FromResult(true);
        }
    }
}