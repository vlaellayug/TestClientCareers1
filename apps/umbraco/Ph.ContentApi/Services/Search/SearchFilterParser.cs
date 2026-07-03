namespace Ph.ContentApi.Services.Search
{
    /// <summary>
    /// Service for parsing and validating search filter and sort parameters.
    /// </summary>
    public class SearchFilterParser : ISearchFilterParser
    {
        private static readonly HashSet<string> allowedFilterFields = new(StringComparer.OrdinalIgnoreCase)
        {
            SearchConstants.FilterFields.ContentType,
            SearchConstants.FilterFields.Name
        };

        private static readonly HashSet<string> allowedSortFields = new(StringComparer.OrdinalIgnoreCase)
        {
            SearchConstants.SortFields.Name,
            SearchConstants.SortFields.CreateDate,
            SearchConstants.SortFields.UpdateDate
        };

        private static readonly HashSet<string> allowedFetchTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            SearchConstants.FetchTypes.Children,
            SearchConstants.FetchTypes.Ancestors,
            SearchConstants.FetchTypes.Descendants,
        };

        /// <summary>
        /// Gets the allowed filter fields for validation.
        /// </summary>
        public IReadOnlySet<string> AllowedFilterFields => allowedFilterFields;

        /// <summary>
        /// Gets the allowed sort fields for validation.
        /// </summary>
        public IReadOnlySet<string> AllowedSortFields => allowedSortFields;

        /// <summary>
        /// Gets the allowed fetch values for validation.
        /// </summary>
        public IReadOnlySet<string> AllowedFetchValues => allowedFetchTypes;

        /// <summary>
        /// Parses filter strings in format "field:value" and validates against allowed fields.
        /// </summary>
        public IEnumerable<(string field, string value)>? ParseFilters(string[] filterStrings)
        {
            var parsedFilters = new List<(string field, string value)>();

            foreach (var filterItem in filterStrings)
            {
                if (string.IsNullOrEmpty(filterItem))
                    continue;

                var parts = filterItem.Split(SearchConstants.Formatting.Delimiter, SearchConstants.Formatting.ExpectedPartsCount);
                if (parts.Length != SearchConstants.Formatting.ExpectedPartsCount)
                    return null;

                var field = parts[0].Trim();
                var value = parts[1].Trim();

                if (string.IsNullOrEmpty(value))
                    continue;

                if (!AllowedFilterFields.Contains(field))
                    return null;

                parsedFilters.Add((field, value));
            }

            return parsedFilters;
        }

        /// <summary>
        /// Parses sort strings in format "field:direction" and validates against allowed fields.
        /// </summary>
        public IEnumerable<(string field, bool ascending)>? ParseSorts(string[] sortStrings)
        {
            var parsedSorts = new List<(string field, bool ascending)>();

            foreach (var sortItem in sortStrings)
            {
                if (string.IsNullOrEmpty(sortItem))
                    continue;

                var parts = sortItem.Split(SearchConstants.Formatting.Delimiter, SearchConstants.Formatting.ExpectedPartsCount);
                if (parts.Length != SearchConstants.Formatting.ExpectedPartsCount)
                    return null;

                var field = parts[0].Trim();
                var direction = parts[1].Trim().ToLowerInvariant();

                if (direction != SearchConstants.SortDirections.Ascending && direction != SearchConstants.SortDirections.Descending)
                    return null;

                if (!AllowedSortFields.Contains(field))
                    return null;

                parsedSorts.Add((field, direction == SearchConstants.SortDirections.Ascending));
            }

            return parsedSorts;
        }

        /// <summary>
        /// Parses and validates fetch parameter (e.g., "ancestors:id", "children:path").
        /// </summary>
        public (string type, string property)? ParseFetch(string? fetchValue)
        {
            if (string.IsNullOrWhiteSpace(fetchValue))
                return null;

            var trimmedValue = fetchValue.Trim().ToLowerInvariant();

            var parts = trimmedValue.Split(SearchConstants.Formatting.Delimiter);
            if (parts.Length != SearchConstants.Formatting.ExpectedPartsCount)
                return null;


            if (!AllowedFetchValues.Contains(parts[0]))
                return null;


            return (parts[0], parts[1]);
        }
    }
}