namespace Ph.JobsBoard.Facets
{
    /// <summary>
    /// Holds faceted filter values with counts from Azure Search
    /// </summary>
    public class JobSearchFacets
    {
        public List<FacetValueCount> Teams { get; set; } = [];

        public List<FacetValueCount> SubTeams { get; set; } = [];

        public List<FacetValueCount> EmploymentTypes { get; set; } = [];

        public List<FacetValueCount> WorkPatterns { get; set; } = [];

        public List<FacetValueCount> Companies { get; set; } = [];

        public List<FacetValueCount> Countries { get; set; } = [];

        public List<FacetValueCount> Regions { get; set; } = [];

        public List<FacetValueCount> Locations { get; set; } = [];

        public List<FacetValueCount> ContractTypes { get; set; } = [];

        public List<FacetValueCount> ExperienceLevels { get; set; } = [];

        public List<FacetValueCount> Divisions { get; set; } = [];

        // Hierarchical mappings (from lookup service)
        public Dictionary<string, List<string>>? CountryToRegionMapping { get; set; }

        public Dictionary<string, List<string>>? CountryToCityMapping { get; set; }

        public Dictionary<string, List<string>>? RegionToCityMapping { get; set; }

        public Dictionary<string, List<string>>? TeamToSubTeamMappings { get; set; }
    }
}