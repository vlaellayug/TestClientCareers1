namespace Ph.Modules.Webhooks.Content.Models
{
    /// <summary>
    /// Represents a content item that references the main content in a webhook payload.
    /// </summary>
    public class WebhookContentReference
    {
        /// <summary>
        /// The name of the referencing content.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The unique identifier (GUID key) of the referencing content.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The content type alias of the referencing content.
        /// </summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>
        /// The route information for all cultures of the referencing content.
        /// </summary>
        public List<WebhookRoute> Routes { get; set; } = [];
    }
}
