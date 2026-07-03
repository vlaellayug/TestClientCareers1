namespace Ph.Dashboards.Models
{
    /// <summary>
    /// The response message from the AI content adviser
    /// </summary>
    public sealed class AdviserResponse
    {
        public AdviserResponse()
        {
        }

        public AdviserResponse(string text)
        {
            this.Text = text;
        }

        /// <summary>
        /// The response text
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Whether the response has text
        /// </summary>
        public bool HasText => !string.IsNullOrWhiteSpace(this.Text);
    }
}
