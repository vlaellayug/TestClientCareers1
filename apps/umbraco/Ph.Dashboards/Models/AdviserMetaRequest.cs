namespace Ph.Dashboards.Models
{
    /// <summary>
    /// Represents a request made to the content adviser for metadata
    /// </summary>
    public sealed class AdviserMetaRequest : OpenAIRequestBase
    {
        /// <summary>
        /// Gets the page ID being requested
        /// </summary>
        public int PageId { get; set; }

        /// <summary>
        /// Gets the culture of the page being requested
        /// </summary>
        public string? Culture { get; set; }
    }
}
