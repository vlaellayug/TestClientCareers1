using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blog
{
    /// <summary>
    /// Represents the root of the blog that lists all child posts
    /// </summary>
    [PublishedModel("blog")]
    public sealed class BlogListing : BlogPostsPagedBase
    {
        public BlogListing(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the blogs RSS feed
        /// </summary>
        public ApiContentSummary? RssFeed
        {
            get
            {
                var rssFeed = this.FirstChild(x => x.IsDocumentType("blogRSSFeed"));
                return rssFeed != null ? new ApiContentSummary(rssFeed) : null;
            }
        }

        public IEnumerable<BlogPostSummary> BlogPosts => this.Descendants<BlogPost>().OrderByDescending(x => x.DisplayDate).Select(x => new BlogPostSummary(x));
    }
}