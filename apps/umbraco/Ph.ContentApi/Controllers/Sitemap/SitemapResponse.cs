namespace Ph.ContentApi.Controllers.Sitemap
{
    public class SitemapResponse
    {
        public List<SitemapItem> Items { get; set; } = [];
    }

    public class SitemapItem
    {
        public required string Url { get; set; }

        public DateTime? LastModified { get; set; }

    }
}
