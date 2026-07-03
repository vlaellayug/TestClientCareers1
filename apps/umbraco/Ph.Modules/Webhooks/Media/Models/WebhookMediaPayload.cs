using Ph.Modules.Webhooks.Content.Models;

namespace Ph.Modules.Webhooks.Media.Models
{
    /// <summary>
    /// Represents the webhook payload for media events.
    /// </summary>
    public class WebhookMediaPayload
    {
        /// <summary>
        /// The internal ID of the media item.
        /// </summary>
        public int MediaId { get; set; }

        /// <summary>
        /// The unique identifier (GUID key) of the media item.
        /// </summary>
        public Guid MediaKey { get; set; }

        /// <summary>
        /// The media type alias (e.g., "Image", "File").
        /// </summary>
        public string MediaType { get; set; } = string.Empty;

        /// <summary>
        /// The name of the media item.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The timestamp when the media was updated.
        /// </summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>
        /// Content pages that reference this media item.
        /// </summary>
        public List<WebhookContentReference> Pages { get; set; } = [];
    }
}
