using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.JobsBoard.DataSources
{
    /// <summary>
    /// Custom datasource for loading location categories from the ATS and then adding them to a Contentment Data List
    /// Note that this currently uses the Identifier lookups written by the import, which is a Dictionary. The assumption is
    /// that the Key is the City (or location) name and the value is the identifier, which should be the "friendly" name shown in the picker (eg. City, Region) or (City, Region, Country)
    /// </summary>
    /// <remarks>
    /// See https://github.com/leekelleher/umbraco-contentment/blob/develop/docs/editors/data-list.md
    /// </remarks>
    public sealed class AtsLocationDataSource : IDataListSource
    {
        // we use lazy to ensure our composer has run first
        private readonly Lazy<IJobBoardDataService> dataService;
        private readonly Lazy<ISiteService> siteService;

        public AtsLocationDataSource(Lazy<IJobBoardDataService> dataService, Lazy<ISiteService> siteService)
        {
            this.dataService = dataService;
            this.siteService = siteService;
        }

        public string Name => "ATS Locations";

        public string Description => "A list of location categories from the ATS";

        public string Icon => "icon-pin-location";

        public OverlaySize OverlaySize => OverlaySize.Small;

        public Dictionary<string, object> DefaultValues => new();

        public IEnumerable<ConfigurationField> Fields => [];

        public string Group => string.Empty;

        /// <summary>
        /// Gets the list of location items by combining the ATS locations with any added in Umbraco
        /// </summary>
        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            var locations = this.dataService.Value.GetLocations();

            var additionalLocations = this.siteService.Value.GetJobDataSettings()?.Locations;

            if (additionalLocations != null && additionalLocations.Any())
            {
                locations = locations.Concat(additionalLocations).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c);
            }

            var items = locations.Select(location => new DataListItem()
            {
                Name = location,
                Value = location,
                Icon = this.Icon
            });

            return items;
        }
    }
}
