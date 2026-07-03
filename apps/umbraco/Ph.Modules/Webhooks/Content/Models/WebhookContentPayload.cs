namespace Ph.Modules.Webhooks.Content.Models
{
    /// <summary>
    /// Represents the webhook payload for content events.
    /// </summary>
    public class WebhookContentPayload
    {
        /// <summary>
        /// The name of the content.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The unique identifier (GUID key) of the content.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The content type alias.
        /// </summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>
        /// The routes for the content, one per published culture.
        /// For invariant content, contains a single route with null Culture.
        /// </summary>
        public List<WebhookRoute> Routes { get; set; } = [];

        /// <summary>
        /// Content items that reference this content via relations.
        /// </summary>
        public List<WebhookContentReference> ReferencedBy { get; set; } = [];
    }
}
