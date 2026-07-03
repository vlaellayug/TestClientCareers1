using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Modules.HeadlessPreview.Extensions;
using Ph.Modules.HeadlessPreview.Models;
using Ph.Modules.HeadlessPreview.Services;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Modules.HeadlessPreview.Controllers
{
    /// <summary>
    /// API controller for headless preview functionality.
    /// Provides endpoints to generate preview URLs with JWT tokens for headless CMS setups.
    ///
    /// This is a customized implementation based on the Our.Umbraco.HeadlessPreview package
    /// (https://github.com/jesperweber/Our.Umbraco.HeadlessPreview) that has been brought
    /// in-house to allow for project-specific modifications and simplified configuration.
    /// </summary>
    [PluginController("headlesspreview")]
    public class HeadlessPreviewApiController : UmbracoAuthorizedApiController
    {
        private readonly IUmbracoContextFactory _umbracoContextFactory;
        private readonly IDomainService domainService;
        private readonly ITemplateUrlConfigurator templateUrlConfigurator;
        private readonly ITemplateUrlParser templateUrlParser;
        private readonly ILogger<HeadlessPreviewApiController> logger;
        private readonly HeadlessPreviewOptions options;

        public HeadlessPreviewApiController(
            IUmbracoContextFactory umbracoContextFactory,
            IDomainService domainService,
            ITemplateUrlConfigurator templateUrlConfigurator,
            ITemplateUrlParser templateUrlParser,
            ILogger<HeadlessPreviewApiController> logger,
            IOptions<HeadlessPreviewOptions> options)
        {
            _umbracoContextFactory = umbracoContextFactory;
            this.domainService = domainService;
            this.templateUrlConfigurator = templateUrlConfigurator;
            this.templateUrlParser = templateUrlParser;
            this.logger = logger;
            this.options = options.Value;
        }

        /// <summary>
        /// Returns the headless preview URL for the specified content node.
        /// Used by JavaScript to open the preview in a new window.
        /// </summary>
        /// <param name="nodeId">The Umbraco content node ID.</param>
        /// <param name="culture">The culture/language code (e.g., "en-US").</param>
        /// <returns>The full preview URL including JWT token.</returns>
        [HttpGet]
        public IActionResult GetPreviewUrl(int nodeId, string culture)
        {
            var result = BuildPreviewUrl(nodeId, culture);
            if (result.Error != null)
            {
                return result.Error;
            }

            return Ok(result.Url);
        }

        /// <summary>
        /// Returns the preview mode configuration.
        /// Returns "UseHeadlessPreview" if AddHeadlessPreview() was called in Program.cs,
        /// otherwise returns "UseStandardPreview" to use the default Umbraco preview.
        /// </summary>
        /// <returns>The preview mode configuration.</returns>
        [HttpGet]
        public IActionResult GetPreviewMode()
        {
            // Returns the preview mode based on whether headless preview is enabled.
            // When AddHeadlessPreview() is called, _options.Enabled is set to true.
            var previewMode = options.Enabled
                ? "UseHeadlessPreview"
                : "UseStandardPreview";

            return Ok(new
            {
                isSuccess = true,
                data = new { previewMode }
            });
        }

        /// <summary>
        /// Builds the preview URL for the specified content node.
        /// </summary>
        private (string? Url, IActionResult? Error) BuildPreviewUrl(int nodeId, string culture)
        {
            var templateUrl = templateUrlConfigurator.Configure();

            if (string.IsNullOrEmpty(templateUrl))
            {
                logger.LogError("Headless Preview template URL is not configured.");
                return (null, Problem("Headless Preview template URL is not configured.", statusCode: StatusCodes.Status500InternalServerError));
            }

            var placeHolders = templateUrlParser.GetPlaceHolders(templateUrl);
            var hostname = string.Empty;
            string? nodePath;

            using (var contextReference = _umbracoContextFactory.EnsureUmbracoContext())
            {
                var publishedContent = contextReference.UmbracoContext.Content?.GetById(true, nodeId);

                if (publishedContent == null)
                {
                    logger.LogError("No content found with id '{NodeId}'", nodeId);
                    return (null, Problem($"No content found with id '{nodeId}'", statusCode: StatusCodes.Status404NotFound));
                }

                nodePath = publishedContent.BuildPathForUnpublishedNode(_umbracoContextFactory, culture);

                if (placeHolders.Contains(TemplateUrlPlaceHolder.Hostname))
                {
                    hostname = GetHostnameForContent(publishedContent, culture);
                }
            }

            var previewUrl = templateUrlParser.Parse(templateUrl, hostname, nodePath ?? string.Empty);
            return (previewUrl, null);
        }

        /// <summary>
        /// Gets the hostname for the content item by checking assigned domains on the node or its ancestors.
        /// </summary>
        private string GetHostnameForContent(Umbraco.Cms.Core.Models.PublishedContent.IPublishedContent publishedContent, string culture)
        {
            foreach (var parentOrSelf in publishedContent.AncestorsOrSelf())
            {
                var domain = domainService.GetAssignedDomains(parentOrSelf.Id, false)
                    .FirstOrDefault(x => string.IsNullOrWhiteSpace(culture) || x.LanguageIsoCode == culture);

                if (domain != null)
                {
                    return domain.DomainName;
                }
            }

            return string.Empty;
        }
    }
}
