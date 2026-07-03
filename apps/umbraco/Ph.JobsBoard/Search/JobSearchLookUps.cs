namespace Ph.JobsBoard.Search
{
    /// <summary>
    /// Container for the lookups that are used in the job search
    /// </summary>
    public sealed class JobSearchLookUps
    {
        /// <summary>
        /// Gets the job team categories / departments
        /// </summary>
        public IEnumerable<string> Teams { get; set; } = [];

        /// <summary>
        /// Gets localized display labels for team values, keyed by canonical value.
        /// </summary>
        public Dictionary<string, string> TeamLabels { get; set; } = [];

        /// <summary>
        /// Gets the job sub team categories / departments
        /// </summary>
        public IEnumerable<string> SubTeams { get; set; } = [];

        /// <summary>
        /// Gets localized display labels for sub-team values, keyed by canonical value.
        /// </summary>
        public Dictionary<string, string> SubTeamLabels { get; set; } = [];

        /// <summary>
        /// Gets the job locations (cities)
        /// </summary>
        public IEnumerable<string> Locations { get; set; } = [];

        /// <summary>
        /// Gets localized display labels for location values, keyed by canonical value.
        /// </summary>
        public Dictionary<string, string> LocationLabels { get; set; } = [];

        /// <summary>
        /// Gets the job regions
        /// </summary>
        public IEnumerable<string> Regions { get; set; } = [];

        /// <summary>
        /// Gets localized display labels for region values, keyed by canonical value.
        /// </summary>
        public Dictionary<string, string> RegionLabels { get; set; } = [];

        /// <summary>
        /// Gets the job countries
        /// </summary>
        public IEnumerable<string> Countries { get; set; } = [];

        /// <summary>
        /// Gets localized display labels for country values, keyed by canonical value.
        /// </summary>
        public Dictionary<string, string> CountryLabels { get; set; } = [];

        /// <summary>
        /// Gets the job contract types
        /// </summary>
        public IEnumerable<string> ContractTypes { get; set; } = [];

        /// <summary>
        /// Gets localized display labels for contract type values, keyed by canonical value.
        /// </summary>
        public Dictionary<string, string> ContractTypeLabels { get; set; } = [];

        /// <summary>
        /// Gets the job working pattern eg. Hbrid, Remote, On-Site etc.
        /// </summary>
        public IEnumerable<string> WorkPatterns { get; set; } = [];

        /// <summary>
        /// Gets localized display labels for work pattern values, keyed by canonical value.
        /// </summary>
        public Dictionary<string, string> WorkPatternLabels { get; set; } = [];

        /// <summary>
        /// Gets the job companies / brands
        /// </summary>
        public IEnumerable<string> Companies { get; set; } = [];

        /// <summary>
        /// Gets localized display labels for company values, keyed by canonical value.
        /// </summary>
        public Dictionary<string, string> CompanyLabels { get; set; } = [];

        /// <summary>
        /// Gets the job experience levels
        /// </summary>
        public IEnumerable<string> ExperienceLevels { get; set; } = [];

        /// <summary>
        /// Gets localized display labels for experience level values, keyed by canonical value.
        /// </summary>
        public Dictionary<string, string> ExperienceLevelLabels { get; set; } = [];

        /// <summary>
        /// Gets the job employment types
        /// </summary>
        public IEnumerable<string> EmploymentTypes { get; set; } = [];

        /// <summary>
        /// Gets localized display labels for employment type values, keyed by canonical value.
        /// </summary>
        public Dictionary<string, string> EmploymentTypeLabels { get; set; } = [];

        /// <summary>
        /// Gets the job divisions
        /// </summary>
        public IEnumerable<string> Divisions { get; set; } = [];

        /// <summary>
        /// Gets localized display labels for division values, keyed by canonical value.
        /// </summary>
        public Dictionary<string, string> DivisionLabels { get; set; } = [];

        /// <summary>
        /// Gets the mapping of Countries to their associated Regions.
        /// Key: Country name, Value: List of Region names that belong to that Country.
        /// Used to filter Regions based on selected Countries in the job search.
        /// </summary>
        public Dictionary<string, List<string>>? CountryToRegionMapping { get; set; } = [];

        /// <summary>
        /// Gets the mapping of Countries to their associated Cities.
        /// Key: Country name, Value: List of City names (locations) that belong to that Country.
        /// Used to filter Locations based on selected Countries when no Regions are selected.
        /// </summary>
        public Dictionary<string, List<string>>? CountryToCityMapping { get; set; } = [];

        /// <summary>
        /// Gets the mapping of Regions to their associated Cities.
        /// Key: Region name, Value: List of City names (locations) that belong to that Region.
        /// Used to filter Locations based on selected Regions in the job search.
        /// </summary>
        public Dictionary<string, List<string>>? RegionToCityMapping { get; set; } = [];

        /// <summary>
        /// Gets the mapping of Teams to their associated SubTeams.
        /// Key: Team name, Value: List of SubTeam names that belong to that Team.
        /// Used to filter SubTeams based on selected Teams in the job search.
        /// </summary>
        public Dictionary<string, List<string>>? TeamToSubTeamMappings { get; set; } = [];

        /// <summary>
        /// Gets the job search order by values
        /// </summary>
        public Dictionary<string, int>? OrderByValues { get; set; }

        /// <summary>
        /// Gets the empty search lookups
        /// </summary>
        public static readonly JobSearchLookUps Empty = new();
    }
}
