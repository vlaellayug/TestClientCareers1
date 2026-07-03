namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Configuration for how job detail fields should be displayed in the UI
    /// </summary>
    public class JobDetailDisplayMetadata
    {
        /// <summary>
        /// Fields to display in the masthead banner at the top of the job detail page
        /// </summary>
        public List<FieldDisplayConfig> MastFields { get; set; } = [];

        /// <summary>
        /// Fields to display for related jobs (e.g., teams, locations)
        /// Configures which fields show icons and how they are formatted
        /// </summary>
        public List<FieldDisplayConfig> RelatedJobFields { get; set; } = [];

        /// <summary>
        /// Fields to display in the expanded section at the bottom of the job detail page.
        /// Used when "View All" is clicked to show additional fields like all locations, teams, etc.
        /// The Label property on each FieldDisplayConfig can be used as the display heading.
        /// </summary>
        public List<FieldDisplayConfig> ExpandedFields { get; set; } = [];
    }
}
