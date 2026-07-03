using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    [PluginController("phanalytics")]
    public sealed class AnalyticsApiController : UmbracoAuthorizedJsonController
    {
        private readonly IOptions<AnalyticsConfig> config;

        public AnalyticsApiController(IOptions<AnalyticsConfig> config)
        {
            this.config = config;
        }

        public ActionResult<AnalyticsConfig> GetConfig()
        {
            return config.Value;
        }
    }
}
