namespace Ph.Dashboards.Models
{
    /// <summary>
    /// Represents a culture with content
    /// </summary>
    public sealed class ContentCulture
    {
        public int Id { get; set; }

        public string? Culture { get; set; }

        public string Url { get; set; } = "#";

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Heading { get; set; } = string.Empty;

        public bool TitleUpdated { get; set; }

        public bool DescriptionUpdated { get; set; }
    }
}
