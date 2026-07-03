using Umbraco.Cms.Core.Sections;

namespace Ph.Dashboards.Sections
{
    /// <summary>
    /// Creates the custom Vacancies section
    /// </summary>
    public sealed class VacanciesSection : ISection
    {
        /// <inheritdoc />
        public string Alias => VacanciesSettings.SectionAlias;

        /// <inheritdoc />
        public string Name => VacanciesSettings.SectionName;
    }
}
