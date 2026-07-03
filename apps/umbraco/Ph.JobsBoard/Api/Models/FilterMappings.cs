namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Represents hierarchical mappings for dependent filters
    /// </summary>
    public class FilterMappings
    {
        /// <summary>
        /// Gets or sets the mapping of Countries to their associated Regions
        /// </summary>
        public Dictionary<string, List<string>>? CountryToRegion { get; set; }

        /// <summary>
        /// Gets or sets the mapping of Countries to their associated Cities
        /// </summary>
        public Dictionary<string, List<string>>? CountryToCity { get; set; }

        /// <summary>
        /// Gets or sets the mapping of Regions to their associated Cities
        /// </summary>
        public Dictionary<string, List<string>>? RegionToCity { get; set; }

        /// <summary>
        /// Gets or sets the mapping of Teams to their associated SubTeams
        /// </summary>
        public Dictionary<string, List<string>>? TeamToSubTeam { get; set; }

        /// <summary>
        /// Gets or sets the inverted mapping of SubTeams to their parent Team
        /// </summary>
        public Dictionary<string, string>? SubTeamToTeam { get; set; }
    }
}
