using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Helpers;
using Ph.Examine.Searcher;
using Ph.Modules.Language;
using Ph.Modules.Services;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;

namespace Ph.Modules.Blog
{
    /// <summary>
    /// Service for querying the blog
    /// </summary>
    public sealed class BlogService : SearchableNodeService
    {
        private readonly ITagQuery tagQuery;

        /// <summary>
        /// Get the name of the default Tag group that is used
        /// </summary>
        public const string TagGroup = "default";

        /// <summary>
        /// Instantiate the service from any content within the blog
        /// </summary>
        /// <param name="siteService">The site service</param>
        /// <param name="languageSettings">The language settings</param>
        /// <param name="tagQuery">The Umbraco tag query service</param>
        /// <param name="contentQuery">The published content query</param>
        /// <param name="examineSearcher">The examine searcher </param>
        public BlogService(ISiteService siteService, ILanguageSettings languageSettings, ITagQuery tagQuery, IPublishedContentQuery contentQuery, IExamineSearcher examineSearcher, IPublishedValueFallback publishedValueFallback)
            : base(languageSettings, examineSearcher, contentQuery)
        {
            this.tagQuery = tagQuery ?? throw new ArgumentNullException(nameof(tagQuery));
            this.BlogNode = siteService.GetBlog();
        }

        /// <summary>
        /// Gets the root blog node
        /// </summary>
        public BlogListing? BlogNode { get; private set; }

        /// <summary>
        /// Gets whether a blog node has been found
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(BlogNode))]
        public bool HasBlogNode => this.BlogNode != null;

        /// <summary>
        /// Gets the blog categories
        /// </summary>
        public IEnumerable<BlogCategory> GetCategories()
        {
            return this.BlogNode?.Children<BlogCategory>() ?? [];
        }

        /// <summary>
        /// Gets all posts, unordered
        /// </summary>
        /// <param name="culture">The optional culture</param>
        /// <returns>All blog posts, unordered</returns>
        public IEnumerable<BlogPost> GetAllPosts(string? culture = null)
        {
            return this.BlogNode?.Descendants<BlogPost>(culture) ?? [];
        }

        /// <summary>
        /// Filters and searches the blog posts
        /// </summary>
        /// <param name="culture">The optional culture</param>
        /// <param name="category">The optional category Id to filter by</param>
        /// <param name="tags">Optional tag name(s) to filter by</param>
        /// <param name="year">An optional year to filter by</param>
        /// <param name="searchTerm">An optional search term</param>
        /// <param name="author">The optional author Id</param>
        /// <returns>A list of matching blog posts ordered by date descending</returns>
        public Task<IEnumerable<BlogPost>> SearchPostsAsync(string? culture = null, int? category = null, IEnumerable<string>? tags = null, int? year = null, string? searchTerm = null, Guid? author = null, CancellationToken cancellationToken = default)
        {
            IEnumerable<BlogPost>? posts = null;

            if (this.BlogNode == null || cancellationToken.IsCancellationRequested)
            {
                return Task.FromResult<IEnumerable<BlogPost>>([]);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                posts = this.SearchNodesUsingExamine<BlogPost>(this.BlogNode.Id, "blogPost", searchTerm, culture);
            }

            if (tags != null)
            {
                tags = tags.Where(t => !string.IsNullOrWhiteSpace(t)).Take(10);

                IEnumerable<IPublishedContent> query = [];

                foreach (var tag in tags) // will limit to 10 tags just to avoid any potential issues with malicious requests
                {
                    var cleantag = UmbracoTagHelper.UnEscapeTag(tag);

                    if (this.languageSettings != null && this.languageSettings.IsMultiCulture)
                    {
                        query = query.Union(this.tagQuery.GetContentByTag(cleantag, TagGroup, culture));
                    }
                    else
                    {
                        query = query.Union(this.tagQuery.GetContentByTag(cleantag, TagGroup));
                    }
                }

                posts = query.Where(p => p.Parent?.Parent?.Id == this.BlogNode.Id).Cast<BlogPost>();
            }

            posts ??= this.GetAllPosts(culture);

            if (category.HasValue && category.Value > 0)
            {
                posts = posts.Where(p => p.Parent?.Id == category.Value);
            }

            if (year.HasValue && year.Value > 0)
            {
                posts = posts.Where(p => p.DisplayDate.Year == year);
            }

            if (author.HasValue && author.Value != Guid.Empty)
            {
                posts = posts.Where(p => p.Authors != null && p.Authors.Any(a => a.Id == author));
            }

            return Task.FromResult<IEnumerable<BlogPost>>(posts.OrderByDescending(p => p.DisplayDate));
        }

        /// <summary>
        /// Gets all related posts based on the the team(s) and location(s) the post is tagged with
        /// </summary>
        /// <param name="teams">The team page Ids</param>
        /// <param name="locations">The location page Ids</param>
        /// <param name="culture">The culture</param>
        /// <returns>The matching posts (can be empty)</returns>
        public IEnumerable<BlogPost> GetRelatedPosts(IEnumerable<int>? teams, IEnumerable<int>? locations, string? culture = null)
        {
            var posts = this.GetAllPosts(culture);

            if (locations == null && teams == null)
            {
                return [];
            }

            locations ??= [];
            teams ??= [];

            return posts.Where(p => p.PersonalisedData.TeamIds.ContainsAny(teams) || p.PersonalisedData.LocationIds.ContainsAny(locations));
        }

        /// <summary>
        /// Gets all tags in the default tag group ordered by node count descending
        /// </summary>
        /// <param name="culture">The optional culture</param>
        /// <returns>A list of all tags</returns>
        public IEnumerable<TagModel?> GetAllTags(string? culture = null)
        {
            return this.tagQuery.GetAllContentTags(group: BlogService.TagGroup, culture: culture)?.OrderByDescending(x => x?.NodeCount) ?? Enumerable.Empty<TagModel?>();
        }

        /// <summary>
        /// Gets a list of distinct post years
        /// </summary>
        /// <param name="culture">The optional culture</param>
        /// <returns>A list of years</returns>
        public IEnumerable<int> GetBlogArchiveYears(string? culture = null)
        {
            return this.GetAllPosts(culture).Select(p => p.DisplayDate.Year).Distinct().OrderByDescending(y => y);
        }

        /// <summary>
        /// Gets all blog authors
        /// </summary>
        /// <param name="culture">The optional culture</param>
        /// <returns>A list of author nodes</returns>
        public IEnumerable<BlogAuthor> GetAuthors(string? culture = null)
        {
            var authors = this.BlogNode?.FirstChild<BlogAuthorsFolder>(culture)?.Children<BlogAuthor>(culture);
            return authors ?? [];
        }

        /// <summary>
        /// Gets all posts for a blog author
        /// </summary>
        /// <param name="author">The author node</param>
        /// <param name="culture">The optional culture</param>
        /// <returns>A list of posts</returns>
        public IEnumerable<BlogPost> GetPostsForAuthor(BlogAuthor author, string? culture = null)
        {
            if (author == null || !this.HasBlogNode)
            {
                return [];
            }

            var posts = this.GetAllPosts(culture);
            return posts.Where(p => p.HasAuthors && p.Authors.Any(a => a.Id == author.Key)).OrderByDescending(p => p.DisplayDate);
        }

        /// <summary>
        /// Gets the latest X posts
        /// </summary>
        /// <param name="max">The maximum number of posts to return</param>
        /// <param name="culture">An optional culture</param>
        /// <returns>A list of most recent posts</returns>
        public IEnumerable<BlogPost> GetLatestPosts(int max, string? culture = null)
        {
            var posts = this.GetAllPosts(culture);
            return posts.OrderByDescending(p => p.DisplayDate).Take(max);
        }

        /// <summary>
        /// Gets any posts related to this post
        /// </summary>
        /// <param name="post">The post</param>
        /// <param name="max">The maximum posts to fetch</param>
        /// <param name="culture">The current culture</param>
        /// <returns>A list of related posts</returns>
        public List<BlogPost> GetRelatedPostsFor(BlogPost post, int max, string? culture = null)
        {
            var related = (post.Value<IEnumerable<IPublishedContent>>("relatedPosts")?.Cast<BlogPost>() ?? []).ToList();

            if (related.Count < max)
            {
                related.AddRange(GetAllPosts(culture).Where(p => p.Id != post.Id).OrderByDescending(p => p.CalculateSimilarityIndex(post, culture)).ThenByDescending(p => p.DisplayDate).Take(max - related.Count).ToList());
            }

            return related.ToList();
        }
    }
}