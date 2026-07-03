namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Represents a related job with essential information for display
    /// </summary>
    public class RelatedJob
    {
        /// <summary>
        /// Unique job identifier
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Job title
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Job detail page URL
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Team names (comma-separated)
        /// </summary>
        public string Teams { get; set; } = string.Empty;

        /// <summary>
        /// Location display names (comma-separated)
        /// </summary>
        public string Locations { get; set; } = string.Empty;

        /// <summary>
        /// Job publication date for display (ISO 8601 format)
        /// </summary>
        public string DisplayDate { get; set; } = string.Empty;

        /// <summary>
        /// Work pattern (e.g., Full-time, Part-time, Hybrid)
        /// </summary>
        public string WorkPattern { get; set; } = string.Empty;

        /// <summary>
        /// Contract type (e.g., Permanent, Contract)
        /// </summary>
        public string ContractType { get; set; } = string.Empty;
    }
}
