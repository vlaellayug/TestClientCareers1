using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.Modules.Extensions;
using Ph.Modules.Locations;
using Ph.Modules.Sharing;
using Ph.Modules.Teams;
using Schema.NET;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;

namespace Ph.Modules.Blog
{
    /// <summary>
    /// Represents a blog post detail page
    /// </summary>
    public sealed class BlogPost : StandardContentWithBlocksModelBase, IPopulatableContent
    {
        private const int MAX_RELATED_POSTS = 3;
        private BlogCategory? _categoryNode;

        public BlogPost(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var blogService = serviceProvider.GetRequiredService<BlogService>();

            var relatedPosts = blogService.GetRelatedPostsFor(this, MAX_RELATED_POSTS);
            this.RelatedPosts = relatedPosts.Select(p => new BlogPostSummary(p));

            this.BlogUrl = blogService.BlogNode?.Url();
            this.BlogNode = blogService.BlogNode;

            PopulateSchema(serviceProvider);

            return Task.CompletedTask;
        }

        /// <summary>
        /// Converts the blog post to a schema compatible BlogPosting object
        /// </summary>
        /// <param name="serviceProvider"></param>
        private void PopulateSchema(IServiceProvider serviceProvider)
        {
            var httpContextAccessor = serviceProvider.GetRequiredService<IHttpContextAccessor>();
            var defaultLanguageService = serviceProvider.GetRequiredService<IDefaultLanguageService>();
            var tagQuery = serviceProvider.GetRequiredService<ITagQuery>();

            var httpContext = httpContextAccessor.HttpContext;

            if (httpContext != null)
            {
                var organisation = this.SiteSettings().ToOrganization(httpContext);
                var culture = httpContext.GetCulture(defaultLanguageService);

                var url = new Uri(this.Url(culture: culture, mode: UrlMode.Absolute));

                var posting = new BlogPosting()
                {
                    Description = this.Summary?.ToString() ?? string.Empty,
                    Headline = this.Heading.StripTags(),
                    Name = this.Name,
                    MainEntityOfPage = url,
                    Url = url,
                    ArticleSection = this.CategoryName,
                    DateCreated = this.DateCreated,
                    DateModified = this.DateModified,
                    DatePublished = this.DisplayDate,
                    Publisher = organisation
                };

                if (this.HasImage)
                {
                    posting.Image = this.Image.ToImageObject(httpContext) ?? new ImageObject();
                }

                if (this.HasAuthors)
                {
                    posting.Author = this.Authors.Select(p => p.ToPerson(httpContext, culture)).Cast<IPerson>().ToArray();
                }
                else
                {
                    posting.Author = new Person()
                    {
                        Name = this.BlogNode?.DefaultAuthorName ?? ""
                    };
                }

                if (this.Tags.Length != 0)
                {
                    posting.Keywords = string.Join(",", this.Tags.WhereNotNull());
                }

                Schema = posting.ToString();
            }
        }


        /// <summary>
        /// Gets the mast image with specified crop dimensions for the blog post.
        /// </summary>
        [Required]
        [Crop(CropSize.Mast_1216x684, CropDevice.Desktop)]
        [Crop(CropSize.Summary_344x229, CropDevice.Mobile)]
        public override MediaWithCrops? MastImage => this.Value<MediaWithCrops>(PhConstants.Content.Image, fallback: Fallback.ToLanguage);

        /// <summary>
        /// Gets the optional video URL (YouTube or Vimeo) for this blog post.
        /// </summary>
        public string? VideoUrl => this.Value<string>("videoUrl");

        /// <summary>
        /// Get the display date of this blog post
        /// </summary>
        [Required]
        public DateTime DisplayDate => this.Value<DateTime>(PhConstants.Content.DisplayDate, fallback: Fallback.ToDefaultValue, defaultValue: this.CreateDate);

        /// <summary>
        /// Gets the read time
        /// </summary>
        public int ReadTime => this.Value<int>("readTime");

        /// <summary>
        /// Gets the node(s) of any author(s) associated with this blog post. This can be null if there are none.
        /// </summary>
        public IEnumerable<BlogAuthorSummary>? Authors => this.Value<IEnumerable<IPublishedContent>>("author")?.Cast<BlogAuthor>().Select(x => new BlogAuthorSummary(x));

        /// <summary>
        /// Get whether this post has any author(s)
        /// </summary>
        [JsonIgnore]
        [MemberNotNullWhen(returnValue: true, nameof(Authors))]
        public bool HasAuthors => this.Authors != null && this.Authors.Any();


        /// <summary>
        /// Gets the collection of tag strings associated with this blog post.
        /// </summary>
        public string[] Tags => this.Value<IEnumerable<string>>("tags")?.ToArray() ?? [];

        /// <summary>
        /// Gets a reference to the category node that this post is under
        /// </summary>
        [JsonIgnore]
        public BlogCategory CategoryNode
        {
            get
            {
                _categoryNode ??= new BlogCategory(this.Parent ?? this, this.PublishedValueFallback);

                return _categoryNode;
            }
        }

        /// <summary>
        /// Gets the name of the category this post is in
        /// </summary>
        public string CategoryName => this.CategoryNode?.Name ?? "No Category";

        /// <summary>
        /// Gets the URL of the category this post is in
        /// </summary>
        public string CategoryUrl => this.CategoryNode.Url();


        /// <summary>
        /// Gets the parent blog listing node that contains this post.
        /// </summary>
        [JsonIgnore]
        public BlogListing? BlogNode { get; private set; }

        /// <summary>
        /// Gets the URL of the parent blog listing page.
        /// </summary>
        public string? BlogUrl { get; private set; }

        /// <summary>
        /// Gets the collection of related blog posts (maximum 3).
        /// </summary>
        public IEnumerable<BlogPostSummary> RelatedPosts { get; private set; } = [];

        /// <summary>
        /// Gets the collection of personalised teams associated with this blog post.
        /// </summary>
        public IEnumerable<TeamSummary> PersonalisedTeams => this.Value<IEnumerable<IPublishedContent>>("personalisedTeams")?.Cast<Team>().Select(x => new TeamSummary(x)) ?? [];

        /// <summary>
        /// Gets the collection of personalised locations associated with this blog post.
        /// </summary>
        public IEnumerable<LocationSummary> PersonalisedLocations => this.Value<IEnumerable<IPublishedContent>>("personalisedLocations")?.Cast<Location>().Select(x => new LocationSummary(x)) ?? [];

        /// <summary>
        /// Gets the social share settings configured for this blog post.
        /// </summary>
        public SocialShareSettings SocialShareSettings => new SocialShareSettings(this, ShareOptions.Blog);

        /// <summary>
        /// Gets the block list model containing footer content blocks.
        /// </summary>
        public BlockListModel? FooterContentBlocks => this.Value<BlockListModel>("footerContentBlocks");

        /// <summary>
        /// Gets the Schema.org BlogPosting structured data for this blog post. Null if not yet populated or if HttpContext is unavailable.
        /// </summary>
        public string? Schema { get; private set; }
    }
}