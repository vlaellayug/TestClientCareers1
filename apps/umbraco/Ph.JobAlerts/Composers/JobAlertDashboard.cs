using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Dashboards;

namespace Ph.JobAlerts.Composers
{
    /// <summary>
    /// Registers the dashboard with Umbraco
    /// </summary>
    /// <remarks>
    /// See https://docs.umbraco.com/umbraco-cms/extending/dashboards
    /// </remarks>
    public sealed class JobAlertDashboard : IDashboard
    {
        private readonly IOptions<FeaturesConfig> config;

        public JobAlertDashboard(IOptions<FeaturesConfig> config)
        {
            this.config = config;
        }

        public string Alias => "Ph.Dashboard.JobAlerts";

        public string[] Sections => new[]
        {
            Constants.Applications.Content
        };

        public string View => "/App_Plugins/Ph.Dashboard.JobAlerts/jobAlerts.html";

        /// <summary>
        /// Only allow access to editors if job alerts enabled
        /// </summary>
        public IAccessRule[] AccessRules
        {
            get
            {
                if (config.Value.JobAlerts)
                {
                    return [];
                }

                return
                [
                    new AccessRule { Type = AccessRuleType.Deny, Value = Constants.Security.WriterGroupAlias },
                    new AccessRule { Type = AccessRuleType.Deny, Value = Constants.Security.EditorGroupAlias }
                ];
            }
        }
    }
}
