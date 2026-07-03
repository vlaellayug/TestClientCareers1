using Ph.ContentApi.Contracts.Attributes;

namespace Ph.ContentApi.Contracts.Models
{
    [SwaggerSchema]
    public class SitemapPageItem
    {
        public string? Name { get; set; }
        public string? Url { get; set; }
        public int Level { get; set; }
        public List<SitemapPageItem>? Children { get; set; }
    }
}
