using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Logging;
using Ph.Dashboards.Models;
using Ph.Modules;
using Ph.Modules.Meta;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    [PluginController("phseo")]
    public sealed class SeoApiController : UmbracoAuthorizedJsonController
    {
        private readonly IMetaDataService metaDataService;
        private readonly IShortStringHelper shortStringHelper;
        private readonly IUmbracoContextAccessor umbracoContextAccessor;
        private readonly ISiteService siteService;
        private readonly ILogger<SeoApiController> logger;
        private readonly IUrlHelper? urlHelper;

        public SeoApiController(IMetaDataService metaDataService, IShortStringHelper shortStringHelper, IUmbracoContextAccessor umbracoContextAccessor, IUrlHelperFactory urlHelperFactory, IActionContextAccessor actionContextAccessor, ISiteService siteService, ILogger<SeoApiController> logger)
        {
            this.metaDataService = metaDataService ?? throw new ArgumentNullException(nameof(metaDataService));
            this.shortStringHelper = shortStringHelper ?? throw new ArgumentNullException(nameof(shortStringHelper));
            this.umbracoContextAccessor = umbracoContextAccessor ?? throw new ArgumentNullException(nameof(umbracoContextAccessor));
            this.siteService = siteService;
            this.logger = logger;
            if (actionContextAccessor.ActionContext != null)
            {
                this.urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
            }
        }

        /// <summary>
        /// API controller for generator an SEO preview from the passed data from the Umbraco editor
        /// </summary>
        /// <remarks>
        /// /Umbraco/backoffice/phseo/SeoApi/PostSeoData
        /// </remarks>
        [HttpPost]
        public SeoResult PostSeoData([FromBody] SeoRequest request)
        {
            if (request == null)
            {
                this.logger.LogWarning("The SeoRequest to the PostSeoData controller was null");
                return new SeoResult();
            }

            if (request.Url == "This item is not published")
            {
                if (!string.IsNullOrEmpty(request.PageName))
                {
                    request.Url = request.PageName.ToCleanString(shortStringHelper, CleanStringType.UrlSegment);
                }
                else
                {
                    request.Url = "/section/page-name";
                }
            }

            var result = new SeoResult()
            {
                Description = metaDataService.GenerateDescription(request.MetaDescription, request.Summary, request.BodyText, request.MastStrapline),
                Title = metaDataService.GenerateTitle(request.PageName, request.Title, request.Heading, request.SiteName ?? "Your Name", request.MastStrapline),
                Url = metaDataService.GenerateUrl(request.Url)
            };

            IPublishedContent? shareImage = null;

            if (!string.IsNullOrEmpty(request.ShareImage))
            {
                if (Guid.TryParse(request.ShareImage, out Guid imageId))
                {
                    var umbContext = umbracoContextAccessor.GetRequiredUmbracoContext();
                    shareImage = umbContext.Media?.GetById(imageId);
                }
            }

            if (shareImage == null)
            {
                shareImage = siteService.GetSiteSettings().Value<MediaWithCrops?>("socialShareImage");
                result.ShareFallback = true;
            }

            if (shareImage != null && this.urlHelper != null)
            {
                result.ShareImageUrl = urlHelper.GetCropUrl(shareImage, width: 320, height: 126, cropAlias: Crop.Share, htmlEncode: false)?.ToString() ?? string.Empty;
                result.ShareImageId = shareImage.Id;
            }

            return result;
        }
    }
}
