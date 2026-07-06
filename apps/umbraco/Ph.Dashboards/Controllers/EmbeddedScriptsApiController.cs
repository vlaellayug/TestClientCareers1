using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Ph.BasePackage.Core;
using Ph.Dashboards.Models;
using Ph.Modules;
using Ph.ContentBlocks.Elements;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Cookies;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    /// <summary>
    /// API controller used by the custom Ph.Dashboard.Scripts dashboard
    /// </summary>
    [PluginController("phScripts")]
    public sealed class EmbeddedScriptsApiController : UmbracoAuthorizedJsonController
    {
        private readonly ISiteService siteService;
        private readonly IUmbracoContextAccessor umbracoContextAccessor;
        private readonly IWebHostEnvironment environment;

        public EmbeddedScriptsApiController(ISiteService siteService, IUmbracoContextAccessor umbracoContextAccessor, IWebHostEnvironment environment)
        {
            this.siteService = siteService ?? throw new ArgumentNullException(nameof(siteService));
            this.umbracoContextAccessor = umbracoContextAccessor ?? throw new ArgumentNullException(nameof(umbracoContextAccessor));
            this.environment = environment ?? throw new ArgumentNullException(nameof(environment));
        }

        /// <summary>
        /// Returns all published pages that have embedded scripts (including Site Settings),
        /// plus every cookie classification configured in the back-office so the dashboard
        /// can render a chip for each one regardless of usage.
        /// </summary>
        /// <remarks>
        /// /umbraco/backoffice/phScripts/EmbeddedScriptsApi/GetScripts
        /// </remarks>
        public ScriptsDashboardResponse GetScripts()
        {
            var response = new ScriptsDashboardResponse();

            var siteSettings = siteService.GetSiteSettings();
            var cookieCategories = siteService.GetCookiesPage()?.CookieCategories?.ToList() ?? [];

            response.Classifications = cookieCategories.Select(c => new ClassificationInfo { Name = c.Title, Code = c.Code }).ToList();

            var globalScripts = MapScripts(siteSettings.EmbeddedScripts);

            // Google Tag Manager IDs render scripts on the front end when populated.
            // The front-end uses the UAT ID in non-production environments and the Production ID in production,
            // and each field can hold a comma-separated list of GTM IDs - so we mirror that behaviour here.
            var tagManagerScripts = BuildTagManagerScripts(siteSettings, cookieCategories);
            globalScripts.InsertRange(0, tagManagerScripts);

            if (globalScripts.Count > 0)
            {
                response.Pages.Add(new PageScripts
                {
                    NodeId = siteSettings.Id,
                    PageName = "Global (Site Settings)",
                    IsGlobal = true,
                    Scripts = globalScripts
                });
            }

            if (!umbracoContextAccessor.TryGetUmbracoContext(out _))
            {
                return response;
            }

            var home = siteService.GetHomePage();

            if (home == null)
            {
                return response;
            }

            var pages = home.DescendantsOrSelf().OfType<ContentModelBase>().Where(x => x.HasValue(PhConstants.Content.EmbeddedScripts));

            foreach (var page in pages)
            {
                var scripts = MapScripts(page.EmbeddedScripts);

                if (scripts.Count == 0)
                {
                    continue;
                }

                response.Pages.Add(new PageScripts
                {
                    NodeId = page.Id,
                    PageName = page.Name ?? page.Key.ToString(),
                    Url = page.Url(),
                    Scripts = scripts
                });
            }

            return response;
        }

        private List<ScriptItem> BuildTagManagerScripts(SiteSettings siteSettings, IList<CookieCategorySummary> cookieCategories)
        {
            var items = new List<ScriptItem>();

            var isProduction = environment.IsProduction();
            var ids = isProduction ? siteSettings.TagManagerId : siteSettings.TagManagerIdUat;
            var environmentLabel = isProduction ? "Production" : "UAT";

            if (string.IsNullOrWhiteSpace(ids))
            {
                return items;
            }

            // Use the real "Strictly Necessary" cookie category so GTM groups with any other
            // strictly necessary scripts the editor has configured.
            var necessaryCategory = cookieCategories.FirstOrDefault(c => c.Necessary);
            var classification = necessaryCategory?.Title ?? "Strictly Necessary Cookies";
            var classificationCode = necessaryCategory?.Code ?? "N";

            foreach (var rawId in ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                items.Add(new ScriptItem
                {
                    Description = $"Google Tag Manager – {environmentLabel} ({rawId})",
                    Classification = classification,
                    ClassificationCode = classificationCode,
                    Position = "Head"
                });
            }

            return items;
        }

        private static List<ScriptItem> MapScripts(IEnumerable<ScriptEmbed> scripts)
        {
            return scripts.Select(s => new ScriptItem
            {
                Description = s.Description,
                Position = s.PagePosition,
                Classification = s.CookieClassification?.Title ?? "[Not Configured]",
                ClassificationCode = s.CookieClassification?.Code ?? string.Empty
            }).ToList();
        }
    }
}
