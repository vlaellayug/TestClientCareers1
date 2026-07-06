using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts;
using Ph.Modules.Blog;
using Ph.Modules.Locations;
using Ph.Modules.Teams;
using Umbraco.Cms.Core.Dictionary;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// Displays blog posts that can either be manually selected (with optional category and/or tags) or get the latest posts.
    /// Contains logic to populate posts based on configuration similar to delivery API resolvers.
    /// </summary>
    [PublishedModel("blockBlogPosts")]
    public sealed class BlogPostsBlock : IntroTextBlockBase, IPopulatableContent
    {
        public BlogPostsBlock(BlockListItemExtended block) : base(block)
        {
            ColumnLayout = block.Content.Value<int>(PhConstants.Content.ColumnLayout, defaultValue: 2, fallback: Fallback.ToDefaultValue);
        }

        /// <summary>
        /// Gets the number of columns to be used for layout in the blog posts block.
        /// </summary>
        public int ColumnLayout { get; private set; }

        /// <summary>
        /// Gets the text shown in the link
        /// </summary>
        public string? LinkText { get; internal set; }

        /// <summary>
        /// Gets the URL to link to show more posts
        /// </summary>
        public string LinkUrl { get; internal set; } = "#";

        /// <summary>
        /// Gets the posts as BlogPostSummary objects.
        /// </summary>
        public IEnumerable<BlogPostSummary> Posts { get; internal set; } = [];

        /// <summary>
        /// Gets the root blog node
        /// </summary>
        [JsonIgnore]
        public IPublishedContent? BlogNode { get; internal set; }

        /// <summary>
        /// Populates the blog posts based on the block configuration.
        /// This method contains the logic moved from BlogPostsViewComponent.
        /// </summary>
        public async Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var blogService = serviceProvider.GetRequiredService<BlogService>();
            var variationContextAccessor = serviceProvider.GetRequiredService<IVariationContextAccessor>();
            var cultureDictionaryFactory = serviceProvider.GetRequiredService<ICultureDictionaryFactory>();
            var umbracoContextAccessor = serviceProvider.GetRequiredService<IUmbracoContextAccessor>();

            // Set blog node and basic link configuration
            BlogNode = blogService.BlogNode;
            if (BlogNode != null)
            {
                LinkUrl = BlogNode.Url();
                LinkText = Content.Value<string>("linkText") ?? string.Empty;

                // Set default link text from dictionary if not provided
                if (string.IsNullOrWhiteSpace(LinkText) && cultureDictionaryFactory != null)
                {
                    var dict = cultureDictionaryFactory.CreateDictionary();
                    LinkText = dict["View All Posts"] ?? "View all posts";
                }

                // Handle manually selected featured posts
                if (Content.HasValue("featuredPosts"))
                {
                    Posts = Content.Value<IEnumerable<IPublishedContent>>("featuredPosts")?.Cast<BlogPost>().Select(x => new BlogPostSummary(x)) ?? [];
                    return;
                }

                // Handle auto-relate functionality based on current page context
                if (Content.Value<bool>("autoRelate"))
                {
                    await PopulateAutoRelatedPostsAsync(blogService, umbracoContextAccessor, variationContextAccessor);
                    return;
                }

                // Handle category and tag-based filtering
                if (!Posts.Any())
                {
                    await PopulateCategoryTagPostsAsync(blogService, variationContextAccessor);
                }
            }
        }

        /// <summary>
        /// Populates posts based on auto-relate logic using current page context
        /// </summary>
        private Task PopulateAutoRelatedPostsAsync(BlogService blogService, IUmbracoContextAccessor umbracoContextAccessor, IVariationContextAccessor variationContextAccessor)
        {
            IEnumerable<int>? locationIds = null;
            IEnumerable<int>? teamIds = null;

            var parent = umbracoContextAccessor.GetRequiredUmbracoContext()?.PublishedRequest?.PublishedContent;

            switch (parent)
            {
                case IRelatedContentMaps jobDetail:
                    locationIds = jobDetail.LocationPageMap.Values.WhereNotNull().Select(x => x.Id);
                    teamIds = jobDetail.TeamPageMap.Values.WhereNotNull().Select(x => x.Id);
                    break;

                case Location:
                    locationIds = parent.Id.AsEnumerableOfOne();
                    break;

                case Team:
                    teamIds = parent.Id.AsEnumerableOfOne();
                    break;
            }

            Posts = blogService.GetRelatedPosts(teamIds, locationIds, variationContextAccessor.VariationContext?.Culture).Select(x => new BlogPostSummary(x));

            return Task.CompletedTask;
        }

        /// <summary>
        /// Populates posts based on category and tag filtering
        /// </summary>
        private async Task PopulateCategoryTagPostsAsync(BlogService blogService, IVariationContextAccessor variationContextAccessor)
        {
            var category = Content.Value<IPublishedContent>("category");
            var tags = Content.Value<IEnumerable<string>>("tags");

            Posts = (await blogService.SearchPostsAsync(variationContextAccessor.VariationContext?.Culture, category: category?.Id, tags: tags)).Take(3).Select(x => new BlogPostSummary(x));

            // Update link URL based on category and tags
            if (category != null)
            {
                LinkUrl = category.Url();
            }

            if (tags != null && tags.Any())
            {
                LinkUrl += "?" + string.Join("&", tags.Select(t => $"tags={Uri.EscapeDataString(t)}"));
            }
        }
    }
}
