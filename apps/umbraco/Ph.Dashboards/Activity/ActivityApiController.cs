using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Activity
{
    [PluginController("phactivity")]
    public sealed class ActivityApiController : UmbracoAuthorizedJsonController
    {
        private readonly ActivityService activityService;

        public ActivityApiController(ActivityService activityService)
        {
            this.activityService = activityService;
        }

        /// <summary>
        /// Controller for fetching log activity
        /// </summary>
        /// <param name="userId">The optional user ID</param>
        /// <param name="maxItems">The maximum items to fetch</param>
        /// <remarks>
        /// /umbraco/backoffice/phactivity/ActivityApi/GetLogActivity?userId=-1&maxitems=10
        /// </remarks>
        [HttpGet]
        public List<LogEntry> GetLogActivity(int? userId = null, int maxItems = 20)
        {
            return activityService.GetLogActivity(userId, maxItems);
        }
    }
}
