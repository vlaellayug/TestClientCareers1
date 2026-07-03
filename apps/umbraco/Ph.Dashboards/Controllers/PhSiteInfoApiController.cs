using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.Controllers;

namespace Ph.Dashboards.Controllers
{
    /// <summary>
    /// Provides info about the current site
    /// </summary>
    public sealed class PhSiteInfoApiController : UmbracoApiController
    {
        private readonly IOptions<FeaturesConfig> featureConfig;
        private readonly IOptions<PersonalisationConfig> personalisationConfig;
        private readonly IUmbracoVersion umbracoVersion;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly ISiteService siteService;
        private readonly IDomainService domainService;
        private readonly IOptions<ImportConfig> importConfig;
        private readonly IOptions<AnalyticsConfig> analyticsConfig;
        private readonly Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment;
        private readonly IServiceInfo serviceInfo;

        public PhSiteInfoApiController(IOptions<FeaturesConfig> featureConfig, IOptions<PersonalisationConfig> personalisationConfig, IUmbracoVersion umbracoVersion, IWebHostEnvironment webHostEnvironment, ISiteService siteService, IDomainService domainService, IOptions<ImportConfig> importConfig, IOptions<AnalyticsConfig> analyticsConfig, Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment, IServiceInfo serviceInfo)
        {
            this.featureConfig = featureConfig;
            this.personalisationConfig = personalisationConfig;
            this.umbracoVersion = umbracoVersion;
            this.webHostEnvironment = webHostEnvironment;
            this.siteService = siteService;
            this.domainService = domainService;
            this.importConfig = importConfig;
            this.analyticsConfig = analyticsConfig;
            this.hostingEnvironment = hostingEnvironment;
            this.serviceInfo = serviceInfo;
        }

        /// <summary>
        /// Gets info about the site as JSON
        /// </summary>
        /// <param name="key">The key needed to request the info</param>
        /// <returns>JSON key/values</returns>
        /// <remarks>
        /// /umbraco/api/PhSiteInfoApi/SiteInfo?key=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx
        /// </remarks>
        [HttpGet]
        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        public ActionResult<Dictionary<string, string>> SiteInfo(string? key = null)
        {
            if (string.IsNullOrWhiteSpace(key) || !key.InvariantEquals("phc35d5d-d3a1-4da9-9dc0-5558f364ca7b"))
            {
                return NotFound();
            }

            var siteSettings = siteService.GetSiteSettings();

            var dict = new Dictionary<string, string>
            {
                { "Umbraco Version", umbracoVersion.Version.ToString() },
                { "Environment", webHostEnvironment.EnvironmentName },
                { "ASP.NET Version", Environment.Version.ToString() },
                { "Framework Version", RuntimeInformation.FrameworkDescription },
                { "Site Up Time", TimeSpan.FromTicks(Environment.TickCount).ToString() },
                { "Local Date/Time", DateTime.Now.ToString() },
                { "Front Door ID", Request.Headers.GetValue("X-Azure-FDID").ToString() },
                { "ATS Name", importConfig.Value.DataSourceName },
                { "Personalisation", personalisationConfig.Value.Enabled.ToString() },
                { "App URL", hostingEnvironment.ApplicationMainUrl.ToString() },
                { "App Domain", hostingEnvironment.ApplicationMainUrl.Host },
                { "OS", RuntimeInformation.OSDescription }
            };

            serviceInfo.GetServiceInfo().ToList().ForEach(x => dict.TryAdd(x.Key, x.Value));

            if (siteSettings != null)
            {
                if (!string.IsNullOrEmpty(siteSettings.SiteName))
                {
                    dict.Add("Site Name", siteSettings.SiteName);
                }

                if (!string.IsNullOrEmpty(siteSettings.OrganisationName))
                {
                    dict.Add("Organisation Name", siteSettings.OrganisationName);
                }

                var domains = domainService.GetAssignedDomains(siteSettings.HomePage().Id, true);

                dict.Add("Domains", string.Join(", ", domains.Select(x => x.DomainName + ": " + x.LanguageIsoCode)));
            }

            if (analyticsConfig.Value.HasReport)
            {
                dict.Add("Analytics Report", analyticsConfig.Value.ReportUrl);
            }

            PopulateFromModel(featureConfig.Value, dict);

            return dict;
        }

        private static void PopulateFromModel(object model, IDictionary<string, string> values, string prefix = "")
        {
            Type modelType = model.GetType();

            foreach (var prop in modelType.GetProperties().WhereNotNull())
            {
                if (prop != null)
                {
                    var value = prop.GetValue(model, null);

                    string name = prefix + prop.Name;

                    if (value != null)
                    {
                        if (!prop.PropertyType.IsValueType)
                        {
                            PopulateFromModel(value, values, value.GetType().Name + ".");
                        }
                        else
                        {
                            values.Add(name, value.ToString() ?? string.Empty);
                        }
                    }
                    else
                    {
                        values.Add(name, string.Empty);
                    }
                }
            }
        }
    }


}