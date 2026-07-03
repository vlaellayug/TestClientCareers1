using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blog
{
    /// <summary>
    /// Represents a category within the blog
    /// </summary>
    public sealed class BlogCategory : BlogPostsPagedBase
    {
        public BlogCategory(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public IEnumerable<BlogPostSummary>? BlogPosts => this.Children<BlogPost>()?.OrderByDescending(x => x.DisplayDate).Select(x => new BlogPostSummary(x)) ?? [];
    }
}