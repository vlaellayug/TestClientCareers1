using Ph.Modules.Locations;
using Ph.Modules.Teams;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Used to get content from associated categories eg. give an ATS team category you can get associated <see cref="Team"/> page back.
    /// </summary>
    public interface IRelatedContentService
    {
        /// <summary>
        /// Given a list of ATS locations returns a list of matching location pages. The location page may be null if not mapped.
        /// </summary>
        /// <param name="categories">The ATS locations</param>
        /// <returns>A list of matching location pages or an empty list if none found</returns>
        Dictionary<string, Location?> GetLocationPagesFromCategories(IEnumerable<string> categories);

        /// <summary>
        /// Gets the location page from the ATS location name
        /// </summary>
        /// <param name="category">The ATS location name</param>
        /// <returns>The Location page, or null if not found</returns>
        Location? GetLocationPageFromCategory(string category);

        /// <summary>
        /// Given a list of ATS categories returns a map of matching team pages. The team page may be null if not mapped.
        /// </summary>
        /// <param name="categories">The ATS categories</param>
        /// <returns>A list of matching team pages or an empty list if none found</returns>
        Dictionary<string, Team?> GetTeamPagesFromCategories(IEnumerable<string> categories);

        /// <summary>
        /// Gets the team page from the ATS category name
        /// </summary>
        /// <param name="category">The ATS category name</param>
        /// <returns>The Team page, or null if not found</returns>
        Team? GetTeamPageFromCategory(string category);
    }
}