namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Represents a single value option for a filter field
    /// </summary>
    public class FilterValue
    {
        /// <summary>
        /// Gets or sets the display text (will be localized in future)
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the value to send in API request
        /// </summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of jobs matching this filter value from Azure Search facets.
        /// Null if facets are disabled or count is unavailable.
        /// </summary>
        public long? Count { get; set; }
    }
}
