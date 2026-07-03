using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Helpers;
using Ph.ContentApi.Contracts;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blog
{
    /// <summary>
    /// Represents an individual author for a blog post
    /// </summary>
    public sealed class BlogAuthor : BlogPostsPagedBase, IPopulatableContent
    {
        public BlogAuthor(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var blogService = serviceProvider.GetRequiredService<BlogService>();

            this.BlogPosts = blogService.GetPostsForAuthor(this).Select(x => new BlogPostSummary(x));

            return Task.CompletedTask;
        }

        public IEnumerable<BlogPostSummary>? BlogPosts { get; private set; }

        /// <summary>
        /// Gets the author's first name (ie. first word)
        /// </summary>
        public string FirstName => StringHelper.GetFirstWord(this.Name ?? string.Empty);

        public string? Role => this.Value<string>("role");
    }
}