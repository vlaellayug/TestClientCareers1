namespace Ph.Dashboards.Models
{
    /// <summary>
    /// Represents a request made to the content adviser
    /// </summary>
    public sealed class AdviserRequest : OpenAIRequestBase
    {
        /// <summary>
        /// The text prompt to pass to OpenAI
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Hard limit for text sent to API. If longer than this it is truncated.
        /// </summary>
        public int MaxTextLength { get; set; } = 1024;

        /// <summary>
        /// Whether the prompt has text
        /// </summary>
        public bool HasText => !string.IsNullOrWhiteSpace(this.Text);
    }
}
