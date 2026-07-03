namespace Ph.Dashboards.Models
{
    /// <summary>
    /// Base request for OpenAI requests
    /// </summary>
    public abstract class OpenAIRequestBase
    {
        /// <summary>
        /// When true simulates a fake response (for testing without using credits)
        /// </summary>
        public bool SimulateResponse { get; set; } = false;

        /// <summary>
        /// Gets the optional page title
        /// </summary>
        public string PageTitle { get; set; } = string.Empty;

        /// <summary>
        /// Get or set the Umbraco user ID making request
        /// </summary>
        public int UserId { get; set; } = -1;

        /// <summary>
        /// Gets the page content type alias
        /// </summary>
        public string Alias { get; set; } = string.Empty;

        /// <summary>
        /// Gets the parent page alias, if present
        /// </summary>
        public string ParentAlias { get; set; } = string.Empty;

        /// <summary>
        /// Gets the parent page title, if present
        /// </summary>
        public string ParentTitle { get; set; } = string.Empty;
    }
}
