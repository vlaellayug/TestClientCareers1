using System.Text.Json.Serialization;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Represents a model of the sitemap page that lists all pages in the site in a hierarchical manner
    /// </summary>
    public sealed class Sitemap : StandardContentModelBase, IPopulatableContent
    {
        public Sitemap(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        [JsonPropertyName("sitemap")]
        public SitemapPageItem? Pages { get; set; }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            this.Pages = BuildSitemapNode(this.HomePage(), 4);
            return Task.CompletedTask;
        }

        private static SitemapPageItem? BuildSitemapNode(IPublishedContent node, int maxLevel)
        {
            if (node == null || node.Level > maxLevel)
                return null;

            var children = node.ChildrenCollection()
                .Where(x => x.IsInSiteMap())
                .Select(x => BuildSitemapNode(x, maxLevel))
                .WhereNotNull()
                .ToList();

            return new()
            {
                Name = node.Name,
                Url = node.Url(),
                Level = node.Level,
                Children = children
            };
        }
    }
}