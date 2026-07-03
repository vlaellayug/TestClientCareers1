using Umbraco.Cms.Core.Sections;

namespace Ph.Dashboards.Sections
{
    /// <summary>
    /// Creates the custom SEO section
    /// </summary>
    public sealed class SeoSection : ISection
    {
        /// <inheritdoc />
        public string Alias => SeoTreeSettings.SectionAlias;

        /// <inheritdoc />
        public string Name => SeoTreeSettings.SectionName;
    }
}
