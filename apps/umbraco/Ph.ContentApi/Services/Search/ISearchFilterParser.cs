namespace Ph.ContentApi.Services.Search
{
    /// <summary>
    /// Service for parsing and validating search filter and sort parameters.
    /// </summary>
    public interface ISearchFilterParser
    {
        /// <summary>
        /// Parses filter strings in format "field:value" and validates against allowed fields.
        /// </summary>
        /// <param name="filterStrings">Array of filter strings</param>
        /// <returns>Collection of parsed filter pairs, or null if any filter is invalid</returns>
        IEnumerable<(string field, string value)>? ParseFilters(string[] filterStrings);

        /// <summary>
        /// Parses sort strings in format "field:direction" and validates against allowed fields.
        /// </summary>
        /// <param name="sortStrings">Array of sort strings</param>
        /// <returns>Collection of parsed sort pairs, or null if any sort is invalid</returns>
        IEnumerable<(string field, bool ascending)>? ParseSorts(string[] sortStrings);

        /// <summary>
        /// Parses and validates fetch parameter (e.g., "ancestors:id", "children:path").
        /// </summary>
        /// <param name="fetchValue">The fetch parameter value</param>
        /// <returns>Tuple of (type, property), or null if invalid</returns>
        (string type, string property)? ParseFetch(string? fetchValue);

        /// <summary>
        /// Gets the allowed filter fields for validation.
        /// </summary>
        IReadOnlySet<string> AllowedFilterFields { get; }

        /// <summary>
        /// Gets the allowed sort fields for validation.
        /// </summary>
        IReadOnlySet<string> AllowedSortFields { get; }

        /// <summary>
        /// Gets the allowed fetch values for validation.
        /// </summary>
        IReadOnlySet<string> AllowedFetchValues { get; }
    }
}