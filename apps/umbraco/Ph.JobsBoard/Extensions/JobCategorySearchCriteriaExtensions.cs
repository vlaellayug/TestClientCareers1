using Ph.JobsBoard.Search;
using Ph.Modules;
using Ph.Modules.Locations;
using Ph.Modules.Teams;

namespace Ph.JobsBoard.Extensions
{
    /// <summary>
    /// Converts shared category content models into JobBoard search criteria.
    /// </summary>
    public static class JobCategorySearchCriteriaExtensions
    {
        /// <summary>
        /// Converts a <see cref="JobCategoriesBase"/> object to a <see cref="JobSearchCriteria"/> object.
        /// This method uses pattern matching to determine the specific type of <see cref="JobCategoriesBase"/>
        /// and delegates the conversion to type-specific methods where available.
        /// </summary>
        /// <param name="categoriesBase">The <see cref="JobCategoriesBase"/> object to convert.</param>
        /// <returns>A <see cref="JobSearchCriteria"/> object representing the search criteria.</returns>
        public static JobSearchCriteria ToJobSearchCriteria(this JobCategoriesBase categoriesBase)
        {
            // Use pattern matching to handle different derived types of JobCategoriesBase.
            // This allows for type-specific conversion logic.
            return categoriesBase switch
            {
                // If the object is a Location, use its specific conversion method.
                Location location => location.ToJobSearchCriteria(),

                // If the object is a Team, use its specific conversion method.
                Team team => team.ToJobSearchCriteria(),

                // For any other type of JobCategoriesBase, create a default JobSearchCriteria
                // and set the PageSize from the MaxJobs property.
                _ => new JobSearchCriteria { PageSize = categoriesBase.MaxJobs }
            };
        }

        /// <summary>
        /// Converts a <see cref="Location"/> object into a <see cref="JobSearchCriteria"/> object.
        /// This extension method is used to map location-specific data to the search criteria for jobs.
        /// </summary>
        /// <param name="location">The <see cref="Location"/> object to convert.</param>
        /// <returns>A <see cref="JobSearchCriteria"/> object populated with data from the <paramref name="location"/>.</returns>
        public static JobSearchCriteria ToJobSearchCriteria(this Location location)
        {
            // Initialize the JobSearchCriteria with properties from the Location object.
            var criteria = new JobSearchCriteria
            {
                // Map the parent categories of the location to the 'Country' field in the search criteria.
                Country = location.AssociatedParentCategories,

                // Map the associated categories of the location to the 'Location' field in the search criteria.
                Location = location.AssociatedCategories,

                // Set the page size for job results based on the MaxJobs property of the location.
                PageSize = location.MaxJobs
            };

            // Ensure that at least one country or location is specified for the search.
            // If both Country and Location are empty, default the Country to "NO_COUNTRY".
            // This prevents searches that might return all jobs unintentionally if no specific location is set.
            if (!criteria.Country.Any() && !criteria.Location.Any())
            {
                criteria.Country = "NO_COUNTRY".AsEnumerableOfOne();
            }

            return criteria;
        }

        /// <summary>
        /// Converts a <see cref="Team"/> object into a <see cref="JobSearchCriteria"/> object.
        /// This extension method maps the team's associated parent categories and categories to the search criteria's Team and SubTeam properties, respectively.
        /// It also sets the PageSize based on the team's MaxJobs property.
        /// If neither Team nor SubTeam have any associated categories, a default "NO_TEAM" value is assigned to the Team property to ensure a valid search can be performed.
        /// </summary>
        /// <param name="team">The <see cref="Team"/> object to convert.</param>
        /// <returns>A <see cref="JobSearchCriteria"/> object populated with data from the <see cref="Team"/>.</returns>
        public static JobSearchCriteria ToJobSearchCriteria(this Team team)
        {
            // Initialize the JobSearchCriteria with properties from the Team object.
            var criteria = new JobSearchCriteria
            {
                // Map the primary team categories to the 'Team' property of the search criteria.
                Team = team.AssociatedParentCategories,

                // Map the sub-team categories to the 'SubTeam' property of the search criteria.
                SubTeam = team.AssociatedCategories,

                // Set the desired number of jobs per page for the search results.
                PageSize = team.MaxJobs
            };

            // Check if both 'Team' and 'SubTeam' criteria are empty.
            // This condition ensures that the search criteria always has at least one team to search against.
            if (!criteria.Team.Any() && !criteria.SubTeam.Any())
            {
                // If no specific teams or sub-teams are associated, default to searching for jobs not assigned to any team.
                // This is achieved by setting the 'Team' property to a single-element enumerable containing "NO_TEAM".
                criteria.Team = "NO_TEAM".AsEnumerableOfOne();
            }

            return criteria;
        }
    }
}
