using Microsoft.AspNetCore.Mvc;
using Ph.Cognition.Services;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    /// <summary>
    /// Used to call the <see cref="MediaClassifierService"/> to add alt text to images in Media Library
    /// </summary>
    [PluginController("PhMedia")]
    public sealed class MediaApiController : UmbracoAuthorizedJsonController
    {
        private readonly MediaClassifierService mediaClassifierService;

        public MediaApiController(MediaClassifierService mediaClassifierService)
        {
            this.mediaClassifierService = mediaClassifierService;
        }

        [HttpPost]
        /// <summary>
        /// API endpoint triggering the media classifier service that adds alt text to media
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhMedia/MediaApi/AddAltText
        /// </remarks>
        public async Task<MediaClassifierResponse> AddAltText(CancellationToken cancellationToken = default)
        {
            return await this.mediaClassifierService.AddAltTextDescriptionsToMedia(cancellationToken);
        }
    }
}
