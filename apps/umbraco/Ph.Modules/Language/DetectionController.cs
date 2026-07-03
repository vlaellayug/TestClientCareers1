using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Http;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.Attributes;
using Umbraco.Cms.Web.Common.Controllers;

namespace Ph.Modules.Language
{
    [PluginController("language")]
    [InternalRequestsOnly]
    public sealed class DetectionController : UmbracoApiController
    {
        private readonly IOriginDetectionService detectionService;
        private readonly IUmbracoContextAccessor umbracoContextAccessor;
        private readonly IHttpContextAccessor httpContextAccessor;

        public DetectionController(IOriginDetectionService detectionService, IUmbracoContextAccessor umbracoContextAccessor, IHttpContextAccessor httpContextAccessor)
        {
            this.detectionService = detectionService ?? throw new ArgumentNullException(nameof(detectionService));
            this.umbracoContextAccessor = umbracoContextAccessor ?? throw new ArgumentNullException(nameof(umbracoContextAccessor));
            this.httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        }

        /// <summary>
        /// API endpoint for determining what is the best site to suggest for the current user based on their geographic location and browser language preferences
        /// </summary>
        /// <param name="id">The current Umbraco page ID</param>
        /// <param name="countryCode">The Country Code that CloudFlare detected</param>
        /// <param name="siteCodes">The site Culture codes CSV that match the country code</param>
        /// <param name="languageCodes">The browser language codes CSV of the user</param>
        /// <returns>JSON representing the suggestion</returns>
        /// <remarks>
        /// /Umbraco/language/Detection/GetSuggestedSiteData?id=5226&amp;countryCode=GB&amp;siteCodes=en,languageCodes=en,en-US,en-GB
        /// </remarks>
        public async Task<LangData?> GetSuggestedSiteData(int id, string countryCode, string? siteCodes = null, string? languageCodes = null, string? jobId = null, CancellationToken cancellationToken = default)
        {
            if (id < 1)
            {
                return null;
            }

            if (string.IsNullOrEmpty(siteCodes) && string.IsNullOrEmpty(languageCodes))
            {
                return null;
            }

            if (countryCode.Length > 5)
            {
                return null;
            }

            if (Request.IsProbablyABot(checkCookies: false))
            {
                return null;
            }

            if (Request.IsMalicious())
            {
                return null;
            }

            using (var context = umbracoContextAccessor.GetRequiredUmbracoContext())
            {
                var page = context.Content?.GetById(id);

                if (page == null)
                {
                    return null;
                }

                var request = httpContextAccessor.HttpContext?.Request;

                if (request == null)
                {
                    return null;
                }

                var codes = string.IsNullOrEmpty(siteCodes) ? [] : siteCodes.Split(',');

                var langs = string.IsNullOrEmpty(languageCodes) ? [] : languageCodes.Split(',');

                return await detectionService.GetSuggestedSite(page, request, countryCode, codes, langs, jobId, cancellationToken);
            }
        }
    }
}
