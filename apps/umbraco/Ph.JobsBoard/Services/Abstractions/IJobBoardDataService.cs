using Ph.Import.Core.Localization;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Search;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Gets underlying job board data, such as jobs and related lookups
    /// </summary>
    public interface IJobBoardDataService
    {
        /// <summary>
        /// Gets the root job board
        /// </summary>
        JobBoard? JobsBoardRoot { get; }

        /// <summary>
        /// Gets all the look-up values for the dropdowns for the search based on the current criteria
        /// </summary>
        /// <param name="criteria">The current search criteria</param>
        /// <returns>The lookup values</returns>
        JobSearchLookUps GetJobSearchLookUps(JobSearchCriteria criteria, string? culture = null);

        /// <summary>
        /// Gets all countries
        /// </summary>
        IEnumerable<string> GetCountries(string? culture = null);

        /// <summary>
        /// Gets all regions, with option to filter by country
        /// </summary>
        /// <param name="countries">The countries to filter by</param>
        IEnumerable<string> GetRegions(string? culture = null, IEnumerable<string>? countries = null);

        /// <summary>
        /// Gets all distinct locations, with option to filter by region and/or country
        /// </summary>
        IEnumerable<string> GetLocations(string? culture = null, IEnumerable<string>? regions = null, IEnumerable<string>? countries = null);

        /// <summary>
        /// Get all location identifiers. The key is the city name and the value is the identifier.
        /// </summary>
        Dictionary<string, string> GetIdentifiers(string? culture = null);

        /// <summary>
        /// Gets all distinct contract types
        /// </summary>
        IEnumerable<string> GetContractTypes(string? culture = null);

        /// <summary>
        /// Gets all distinct teams
        /// </summary>
        IEnumerable<string> GetTeams(string? culture = null);

        /// <summary>
        /// Gets all distinct sub-teams, optionally filtered by team(s)
        /// </summary>
        IEnumerable<string> GetSubTeams(string? culture = null, IEnumerable<string>? teams = null);

        /// <summary>
        /// Returns the localised lookup options for the supplied lookup file (e.g. "contractTypes")
        /// when a sibling <c>{name}.localized.json</c> is present. Returns an empty collection
        /// when no localised file exists.
        /// </summary>
        IReadOnlyList<LocalizedLookupOption> GetLocalizedOptions(string lookupName);
    }
}