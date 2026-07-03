namespace Ph.Dashboards.Models
{
    /// <summary>
    /// A request item to SEO generator
    /// </summary>
    public sealed class SeoRequest
    {
        public string PageName { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Heading { get; set; } = string.Empty;

        public string SiteName { get; set; } = string.Empty;

        public string MastStrapline { get; set; } = string.Empty;

        public string MetaDescription { get; set; } = string.Empty;

        public string Summary { get; set; } = string.Empty;

        public string BodyText { get; set; } = string.Empty;

        public string Url { get; set; } = string.Empty;

        public string ShareImage { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;
    }
}
