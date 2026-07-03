using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.JobsBoard.DataSources
{
    /// <summary>
    /// Custom datasource for loading team categories from the ATS and then adding them to a Contentment Data List
    /// </summary>
    /// <remarks>
    /// See https://github.com/leekelleher/umbraco-contentment/blob/develop/docs/editors/data-list.md
    /// </remarks>
    public sealed class AtsTeamDataSource : IDataListSource
    {
        // we use lazy to ensure our composer has run first
        private readonly Lazy<IJobBoardDataService> dataService;
        private readonly Lazy<ISiteService> siteService;

        public AtsTeamDataSource(Lazy<IJobBoardDataService> dataService, Lazy<ISiteService> siteService)
        {
            this.dataService = dataService;
            this.siteService = siteService;
        }

        public string Name => "ATS Teams";

        public string Description => "A list of team categories from the ATS";

        public string Icon => "icon-server-alt";

        public OverlaySize OverlaySize => OverlaySize.Small;

        public Dictionary<string, object> DefaultValues => new();

        public IEnumerable<ConfigurationField> Fields => [];

        public string Group => string.Empty;


        /// <summary>
        /// Gets the list of team items by combining the ATS teams with any added in Umbraco
        /// </summary>
        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            var teams = this.dataService.Value.GetTeams();

            var additionalTeams = this.siteService.Value.GetJobDataSettings()?.Teams;

            if (additionalTeams != null && additionalTeams.Any())
            {
                teams = teams.Concat(additionalTeams).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c);
            }

            var items = teams.Select(team => new DataListItem()
            {
                Name = team,
                Value = team,
                Icon = this.Icon
            });

            return items;
        }
    }
}
