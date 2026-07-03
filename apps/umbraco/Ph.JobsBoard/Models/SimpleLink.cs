namespace Ph.JobsBoard.Models
{
    /// <summary>
    /// Represents a simple link with a name and URL
    /// </summary>
    public class SimpleLink
    {
        /// <summary>
        /// The display name
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The URL (defaults to job board search URL if no page exists)
        /// </summary>
        public string Url { get; set; } = string.Empty;
    }
}
