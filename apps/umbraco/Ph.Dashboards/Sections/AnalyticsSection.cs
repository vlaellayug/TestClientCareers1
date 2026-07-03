using Umbraco.Cms.Core.Sections;

namespace Ph.Dashboards.Sections
{
    /// <summary>
    /// The analytics dashboard. This is configured via <see cref="Ph.BasePackage.Configuration.AnalyticsConfig"/> and created in <see cref="AnalyticsTreeController"/>
    /// </summary>
    public sealed class AnalyticsSection : ISection
    {
        public string Alias => AnalyticsTreeSettings.SectionAlias;

        public string Name => AnalyticsTreeSettings.SectionName;
    }
}
