using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.Contentment.DataEditors;

namespace Ph.JobsBoard.DataSources
{
    /// <summary>
    /// Custom datasource for loading sub team categories from the ATS and then adding them to a Contentment Data List
    /// </summary>
    /// <remarks>
    /// See https://github.com/leekelleher/umbraco-contentment/blob/develop/docs/editors/data-list.md
    /// </remarks>
    public sealed class AtsSubTeamDataSource : IDataListSource
    {
        // we use lazy to ensure our composer has run first
        private readonly Lazy<IJobBoardDataService> dataService;
        private readonly Lazy<ISiteService> siteService;

        public AtsSubTeamDataSource(Lazy<IJobBoardDataService> dataService, Lazy<ISiteService> siteService)
        {
            this.dataService = dataService;
            this.siteService = siteService;
        }

        public string Name => "ATS Sub Teams";

        public string Description => "A list of sub team categories from the ATS";

        public string Icon => "icon-server-alt";

        public OverlaySize OverlaySize => OverlaySize.Small;

        public Dictionary<string, object> DefaultValues => new();

        public IEnumerable<ConfigurationField> Fields => [];

        public string Group => string.Empty;

        /// <summary>
        /// Gets the list of sub team items by combining the ATS sub teams with any added in Umbraco
        /// </summary>
        public IEnumerable<DataListItem> GetItems(Dictionary<string, object> config)
        {
            var subTeams = this.dataService.Value.GetSubTeams();

            var additionalSubTeams = this.siteService.Value.GetJobDataSettings()?.SubTeams;

            if (additionalSubTeams != null && additionalSubTeams.Any())
            {
                subTeams = subTeams.Concat(additionalSubTeams).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c);
            }

            var items = subTeams.Select(subTeam => new DataListItem()
            {
                Name = subTeam,
                Value = subTeam,
                Icon = this.Icon
            });

            return items;
        }
    }
}
