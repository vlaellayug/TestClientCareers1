using Umbraco.Cms.Core.Sections;

namespace Ph.ConfigProviders.Sections
{
    /// <summary>
    /// The custom appSettings config section
    /// </summary>
    public sealed class ConfigSection : ISection
    {
        public string Alias => SectionConstants.SectionAlias;

        public string Name => SectionConstants.SectionName;
    }
}
