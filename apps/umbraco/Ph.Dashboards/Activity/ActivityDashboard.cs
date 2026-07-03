using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Dashboards;

namespace Ph.Dashboards.Activity
{
    /// <summary>
    /// Registers the dashboard
    /// </summary>
    [Weight(-8)]
    public sealed class ActivityDashboard : IDashboard
    {
        public string Alias => "Ph.Dashboard.Activity";

        public string[] Sections =>
        [
            Constants.Applications.Content
        ];

        public string View => "/App_Plugins/Ph.Dashboard.Activity/activity.html";

        public IAccessRule[] AccessRules => [];
    }
}
