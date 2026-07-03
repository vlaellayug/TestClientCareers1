using Ph.JobsBoard.Api.Configuration;
using Ph.JobsBoard.Api.Models;
using Ph.JobsBoard.Facets;
using Ph.JobsBoard.Search;

namespace Ph.ContentApi.Controllers.JobBoard.Models
{
    /// <summary>
    /// Represents structured filter metadata for job search with UI configuration
    /// </summary>
    public class JobFiltersResponse
    {
        /// <summary>
        /// Gets or sets the list of filter fields with UI configuration
        /// </summary>
        public List<FilterField> Filters { get; set; } = [];

        /// <summary>
        /// Gets or sets the hierarchical mappings for dependent filters
        /// </summary>
        public FilterMappings Mappings { get; set; } = new();

        /// <summary>
        /// Gets or sets the available sort options for job search results
        /// </summary>
        public List<SortOption> SortOptions { get; set; } = [];

        /// <summary>
        /// Gets the default sort options available for job search
        /// Values map to JobSearchCriteriaOrderBy enum
        /// </summary>
        private static List<SortOption> GetDefaultSortOptions()
        {
            return
            [
                new SortOption { Value = (int)JobSearchCriteriaOrderBy.Relevance, Kind = nameof(JobSearchCriteriaOrderBy.Relevance), Label = "Best Match", IsDefault = false },
                new SortOption { Value = (int)JobSearchCriteriaOrderBy.DisplayDate, Kind = nameof(JobSearchCriteriaOrderBy.DisplayDate), Label = "Newest", IsDefault = true },
                new SortOption { Value = (int)JobSearchCriteriaOrderBy.TitleAscending, Kind = nameof(JobSearchCriteriaOrderBy.TitleAscending), Label = "A-Z", IsDefault = false },
                new SortOption { Value = (int)JobSearchCriteriaOrderBy.JobMatch, Kind = nameof(JobSearchCriteriaOrderBy.JobMatch), Label = "Job Match", IsDefault = false }
            ];
        }

        /// <summary>
        /// Creates a JobFiltersResponse from JobSearchLookUps (no facets/counts)
        /// </summary>
        public static JobFiltersResponse FromJobSearchLookUps(JobSearchLookUps lookups)
        {
            return new JobFiltersResponse
            {
                Filters = FilterFieldConfiguration.BuildFilters(lookups),
                Mappings = new FilterMappings
                {
                    CountryToRegion = lookups.CountryToRegionMapping,
                    CountryToCity = lookups.CountryToCityMapping,
                    RegionToCity = lookups.RegionToCityMapping,
                    TeamToSubTeam = lookups.TeamToSubTeamMappings,
                    SubTeamToTeam = InvertTeamToSubTeam(lookups.TeamToSubTeamMappings)
                },
                SortOptions = GetDefaultSortOptions()
            };
        }

        /// <summary>
        /// Builds the inverted SubTeam → Team mapping from the Team → SubTeams mapping.
        /// When a sub-team appears under more than one team the last team wins.
        /// </summary>
        private static Dictionary<string, string>? InvertTeamToSubTeam(Dictionary<string, List<string>>? teamToSubTeam)
        {
            if (teamToSubTeam == null)
            {
                return null;
            }

            var inverted = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (team, subTeams) in teamToSubTeam)
            {
                foreach (var subTeam in subTeams)
                {
                    inverted[subTeam] = team;
                }
            }
            return inverted;
        }

        /// <summary>
        /// Creates a JobFiltersResponse from JobSearchFacets (hybrid: lookups + facet counts)
        /// </summary>
        public static JobFiltersResponse FromJobSearchFacets(JobSearchLookUps lookups, JobSearchFacets facets)
        {
            return new JobFiltersResponse
            {
                Filters = FilterFieldConfiguration.BuildFilters(lookups, facets),
                Mappings = new FilterMappings
                {
                    CountryToRegion = lookups.CountryToRegionMapping,
                    CountryToCity = lookups.CountryToCityMapping,
                    RegionToCity = lookups.RegionToCityMapping,
                    TeamToSubTeam = lookups.TeamToSubTeamMappings,
                    SubTeamToTeam = InvertTeamToSubTeam(lookups.TeamToSubTeamMappings)
                },
                SortOptions = GetDefaultSortOptions()
            };
        }
    }
}
