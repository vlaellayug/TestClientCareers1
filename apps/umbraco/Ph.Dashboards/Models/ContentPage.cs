namespace Ph.Dashboards.Models
{
    /// <summary>
    /// Represents a page with the content stored for multi-cultures in <see cref="ContentCulture"/>
    /// </summary>
    public sealed class ContentPage
    {
        public ContentPage()
        {
            this.Content = [];
        }

        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string DocType { get; set; } = string.Empty;

        public DateTime Published { get; set; } = default;

        public List<ContentCulture> Content { get; set; }
    }
}
