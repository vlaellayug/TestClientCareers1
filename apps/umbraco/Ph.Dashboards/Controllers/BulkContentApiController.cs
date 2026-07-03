using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.Dashboards.Models;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    [PluginController("phseo")]
    public sealed class BulkContentApiController : UmbracoAuthorizedJsonController
    {
        private static readonly string[] ExcludeDocTypes = ["job", "jobAlertSubscribe", "jobAlertUnsubscribe", "jobMatch", "cookies", "cvUploadForm", "widgetFolder", "siteSettings", "siteSearch", "redirect", "cvSuccessPage", "jobFolder", "pageNotFound", "jobSaved", "jobXmlFeed", "jobApplicationSuccessPage", "siteMap"];

        private readonly ILocalizationService localizationService;
        private readonly IUmbracoContextAccessor umbracoContextAccessor;
        private readonly IContentService contentService;
        private readonly IContentTypeService contentTypeService;
        private readonly ILogger<BulkContentApiController> logger;
        private readonly ISiteService siteService;

        public BulkContentApiController(ILocalizationService localizationService, IUmbracoContextAccessor umbracoContextAccessor, IContentService contentService, IContentTypeService contentTypeService, ILogger<BulkContentApiController> logger, ISiteService siteService)
        {
            this.localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
            this.umbracoContextAccessor = umbracoContextAccessor ?? throw new ArgumentNullException(nameof(umbracoContextAccessor));
            this.contentService = contentService ?? throw new ArgumentNullException(nameof(contentService));
            this.contentTypeService = contentTypeService ?? throw new ArgumentNullException(nameof(contentTypeService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.siteService = siteService;
        }

        /// <summary>
        /// Gets all content pages for all cultures (so can be bulk edited)
        /// </summary>
        /// <remarks>
        /// /Umbraco/backoffice/phseo/BulkContentApi/GetContentPages
        /// </remarks>
        public BulkContent GetContentPages(string? docType = null)
        {
            var bulkContent = new BulkContent()
            {
                ContentPages = []
            };

            var cultures = localizationService.GetAllLanguages().Select(x => x.CultureInfo?.Name);

            if (!this.umbracoContextAccessor.TryGetUmbracoContext(out var umbracoContext))
            {
                return bulkContent;
            }

            var home = siteService.GetHomePage();

            if (home == null)
            {
                return bulkContent;
            }

            var pages = home.DescendantsOrSelf().Where(x => !ExcludeDocTypes.InvariantContains(x.ContentType.Alias) && x.HasTemplate() && x.IsIndexable());

            if (!string.IsNullOrEmpty(docType))
            {
                pages = pages.Where(x => x.ContentType.Alias.InvariantEquals(docType));
            }

            foreach (var page in pages)
            {
                var contentPage = new ContentPage()
                {
                    Id = page.Id,
                    Name = page.Name ?? page.Key.ToString(),
                    DocType = page.ContentType.Alias,
                    Published = page.UpdateDate
                };

                foreach (var culture in cultures)
                {
                    if (page.IsPublished(culture))
                    {
                        var contentCulture = new ContentCulture()
                        {
                            Id = page.Id,
                            Culture = culture,
                            Description = page.Value<string>(PhConstants.Content.MetaDescription, culture: culture) ?? String.Empty,
                            Title = page.Value<string>(PhConstants.Content.MetaTitle, culture: culture) ?? String.Empty,
                            Heading = page.Value<string>(PhConstants.Content.Heading, culture: culture) ?? String.Empty,
                            Url = page.Url(culture: culture)
                        };

                        contentPage.Content.Add(contentCulture);
                    }
                }

                bulkContent.ContentPages.Add(contentPage);
            }

            return bulkContent;
        }

        /// <summary>
        /// Gets all doc types (apart frome excluded)
        /// </summary>
        /// <remarks>
        /// /Umbraco/backoffice/phseo/BulkContentApi/GetDocTypes
        /// </remarks>
        public IEnumerable<KeyValuePair<string, string>> GetDocTypes()
        {
            return this.contentTypeService.GetAll().Where(x => x.DefaultTemplate != null && !ExcludeDocTypes.InvariantContains(x.Alias)).OrderBy(x => x.Name).Select(x => new KeyValuePair<string, string>(x.Alias, x.Name ?? string.Empty)).Prepend(new KeyValuePair<string, string>("", ""));
        }

        /// <summary>
        /// Endpoint to POST updated content pages
        /// </summary>
        /// <remarks>
        /// Only those pages marked as updated are returned
        /// /Umbraco/backoffice/phseo/BulkContentApi/UpdateContentPages
        /// </remarks>
        /// <returns>A response string</returns>
        [HttpPost]
        public BulkContentResponse UpdateContentPages([FromBody] IEnumerable<ContentPage> pages)
        {
            var response = new BulkContentResponse();

            var umbContext = this.umbracoContextAccessor.GetRequiredUmbracoContext();

            var cs = this.contentService;
            int updateCount = 0;
            int successCount = 0;
            int userId = -1; // TODO: Make current user

            foreach (var page in pages.Where(x => x.Content != null))
            {
                if (page.Content.Any(x => x.TitleUpdated || x.DescriptionUpdated))
                {
                    var content = cs.GetById(page.Id);

                    if (content != null)
                    {
                        foreach (var cc in page.Content)
                        {
                            if (cc.TitleUpdated)
                            {
                                content.SetValue(PhConstants.Content.MetaTitle, cc.Title, cc.Culture);
                            }

                            if (cc.DescriptionUpdated)
                            {
                                content.SetValue(PhConstants.Content.MetaDescription, cc.Description, cc.Culture);
                            }
                        }

                        var result = cs.SaveAndPublish(content, userId: userId);
                        updateCount++;

                        if (result.Success)
                        {
                            successCount++;
                        }
                        else
                        {
                            logger.LogWarning("Could not bulk update page '{name}' ({id}) - {result}", page.Name, page.Id, result.Result);
                        }
                    }
                }
            }

            response.Message = $"Updated {successCount} pages out of {updateCount} that had changed.";
            response.Success = successCount == updateCount;

            return response;
        }
    }
}
