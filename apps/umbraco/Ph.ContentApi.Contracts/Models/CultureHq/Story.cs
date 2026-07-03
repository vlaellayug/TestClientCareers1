using System.Collections.Generic;

namespace Ph.ContentApi.Contracts.Models.CultureHq
{
    /// <summary>
    /// A snapshot of a single CultureHQ approved story, taken at the point an editor
    /// selects it in the back office and persisted with the block.
    /// </summary>
    /// <remarks>
    /// This is the canonical contract shape: the back-office proxy returns it, the picker
    /// stores it, and the Content API serialises it (via the custom serialization pipeline)
    /// without ever calling CultureHQ at delivery time. Word-level transcript timing
    /// (<c>transcriptWords</c>) and the search <c>match</c> envelope are deliberately
    /// excluded from the snapshot.
    /// </remarks>
    public sealed class Story
    {
        /// <summary>
        /// Gets or sets the CultureHQ story id.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the story title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the story status (<c>APPROVED</c> or <c>PUBLISHED</c>).
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the public author display name, when available.
        /// </summary>
        public string? Author { get; set; }

        /// <summary>
        /// Gets or sets the campaign the story belongs to, when available.
        /// </summary>
        public Campaign? Campaign { get; set; }

        /// <summary>
        /// Gets or sets the prompt the story was recorded against.
        /// </summary>
        public string? Prompt { get; set; }

        /// <summary>
        /// Gets or sets the story body text.
        /// </summary>
        public string? Body { get; set; }

        /// <summary>
        /// Gets or sets the story transcript.
        /// </summary>
        public string? Transcript { get; set; }

        /// <summary>
        /// Gets or sets the free-text tags.
        /// </summary>
        public IReadOnlyList<string> Tags { get; set; } = [];

        /// <summary>
        /// Gets or sets the structured body tags.
        /// </summary>
        public IReadOnlyList<BodyTag> BodyTags { get; set; } = [];

        /// <summary>
        /// Gets or sets the story media (video, image, gallery, or text).
        /// </summary>
        public Media? Media { get; set; }
    }
}
