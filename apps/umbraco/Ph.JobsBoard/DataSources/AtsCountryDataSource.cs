using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.JobsBoard.DataSources
{
    /// <summary>
    /// Custom datasource for loading countries from the ATS and then adding them to a Contentment Data List
    /// This (obviously) requires a country to be present in the data
    /// </summary>
    /// <remarks>
    /// See https://github.com/leekelleher/umbraco-contentment/blob/develop/docs/editors/data-list.md
    /// </remarks>
    public sealed class AtsCountryDataSource : IDataListSource
    {
        // we use lazy to ensure our composer has run first
        private readonly Lazy<IJobBoardDataService> dataService;
        private readonly Lazy<ISiteService> siteService;

        public AtsCountryDataSource(Lazy<IJobBoardDataService> dataService, Lazy<ISiteService> siteService)
        {
            this.dataService = dataService;
            this.siteService = siteService;
        }

        public string Name => "ATS Countries";

        public string Description => "A list of country locations from the ATS";

        public string Icon => "icon-globe";

        public OverlaySize OverlaySize => OverlaySize.Small;

        public Dictionary<string, object> DefaultValues => new();

        public IEnumerable<ConfigurationField> Fields => [];

        public string Group => string.Empty;

        /// <summary>
        /// Gets the list of country items by combining the ATS cointries with any added in Umbraco
        /// </summary>
        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            var countries = this.dataService.Value.GetCountries();

            var additionalCountries = this.siteService.Value.GetJobDataSettings()?.Countries;

            if (additionalCountries != null && additionalCountries.Any()) 
            {
                countries = countries.Concat(additionalCountries).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c);
            }

            var items = countries.Select(country => new DataListItem() 
            {
                Name = country,
                Value = country,
                Icon = this.Icon
            });

            return items;
        }
    }
}
