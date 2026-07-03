namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Configuration for how job fields should be displayed in the UI
    /// </summary>
    public class JobDisplayMetadata
    {
        /// <summary>
        /// Fields to display on job search result cards
        /// </summary>
        public List<FieldDisplayConfig> SearchResultFields { get; set; } = [];
    }
}
