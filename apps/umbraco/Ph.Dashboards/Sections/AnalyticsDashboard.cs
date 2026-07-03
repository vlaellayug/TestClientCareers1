using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Dashboards;

namespace Ph.Dashboards.Sections
{
    /// <summary>
    /// To make the Analytics full width we need a dashboard...
    /// </summary>
    public sealed class AnalyticsDashboard : IDashboard
    {
        private readonly IOptions<AnalyticsConfig> analyticsConfig;

        public AnalyticsDashboard(IOptions<AnalyticsConfig> analyticsConfig)
        {
            this.analyticsConfig = analyticsConfig;
        }

        public string[] Sections => [AnalyticsTreeSettings.SectionAlias];

        public IAccessRule[] AccessRules => [];

        public string? Alias => AnalyticsTreeSettings.SectionAlias;

        public string? View => this.analyticsConfig.Value.HasReport ? "/App_Plugins/PhAnalytics/BackOffice/analyticsTree/analytics.html" : "/App_Plugins/PhAnalytics/BackOffice/analyticsTree/noreport.html";
    }
}
