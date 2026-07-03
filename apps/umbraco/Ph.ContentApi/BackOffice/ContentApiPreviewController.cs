using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Services;
using Ph.ContentApi.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.ContentApi.BackOffice
{
    /// <summary>
    /// Back-office API controller for previewing ContentApi JSON responses.
    /// </summary>
    [PluginController("PhContentApi")]
    public sealed class PreviewController : UmbracoAuthorizedJsonController
    {
        private readonly IUmbracoContextFactory umbracoContextFactory;
        private readonly IContentJsonSerializationService contentJsonSerializationService;
        private readonly IDefaultLanguageService defaultLanguageService;
        private readonly ILogger<PreviewController> logger;

        public PreviewController(
            IUmbracoContextFactory umbracoContextFactory,
            IContentJsonSerializationService contentJsonSerializationService,
            IDefaultLanguageService defaultLanguageService,
            ILogger<PreviewController> logger)
        {
            this.umbracoContextFactory = umbracoContextFactory;
            this.contentJsonSerializationService = contentJsonSerializationService;
            this.defaultLanguageService = defaultLanguageService;
            this.logger = logger;
        }

        /// <summary>
        /// Gets the ContentApi JSON response for a content item.
        /// </summary>
        /// <param name="id">The content GUID.</param>
        /// <param name="culture">The culture code (optional).</param>
        /// <param name="preview">Whether to get preview (draft) content.</param>
        /// <returns>The serialized content JSON.</returns>
        /// <remarks>
        /// Route: /umbraco/backoffice/PhContentApi/Preview/GetContent
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> GetContent(Guid id, string? culture = null, bool preview = false)
        {
            try
            {
                using var umbContext = this.umbracoContextFactory.EnsureUmbracoContext();

                this.defaultLanguageService.SetCultureOrDefault(culture);

                var contentCache = umbContext.UmbracoContext.Content;
                if (contentCache == null)
                {
                    return NotFound(new { error = "Content cache not available" });
                }

                // GetById with preview parameter gets draft content when preview=true
                var content = contentCache.GetById(preview, id);

                if (content == null)
                {
                    return NotFound(new { error = "Content not found" });
                }

                // Use SerializeToJsonAsync to get properly formatted JSON with camelCase
                var json = await this.contentJsonSerializationService.SerializeToJsonAsync(content);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "Error retrieving content preview for ID {ContentId}", id);
                return StatusCode(500, new { error = "An error occurred while retrieving content" });
            }
        }
    }
}
