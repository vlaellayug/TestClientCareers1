namespace Ph.ContentApi.Contracts.Models.CultureHq
{
    /// <summary>
    /// A structured tag attached to the body of a CultureHQ story.
    /// </summary>
    public sealed class BodyTag
    {
        /// <summary>
        /// Gets or sets the tag type (for example <c>topics</c>).
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the referenced entity id, when available.
        /// </summary>
        public string? EntityId { get; set; }

        /// <summary>
        /// Gets or sets the tag name, when available.
        /// </summary>
        public string? Name { get; set; }
    }
}
