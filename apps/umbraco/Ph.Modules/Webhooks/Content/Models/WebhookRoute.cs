namespace Ph.Modules.Webhooks.Content.Models
{
    /// <summary>
    /// Represents a route in a webhook payload.
    /// </summary>
    public class WebhookRoute
    {
        /// <summary>
        /// The URL path for the content, including the domain prefix if configured.
        /// Format: "{domainName}{path}" (e.g., "example.com/jobs/developer" or "/en/jobs/developer").
        /// </summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>
        /// The culture/language code for this route (e.g., "en-us").
        /// Null for invariant (non-multilingual) content.
        /// </summary>
        public string? Culture { get; set; }
    }
}
