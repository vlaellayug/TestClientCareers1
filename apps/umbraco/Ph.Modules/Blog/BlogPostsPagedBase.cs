using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blog
{
    /// <summary>
    /// Represents a base model that can contain a list of paginated blog posts
    /// </summary>
    public class BlogPostsPagedBase : StandardContentModelBase, IHasBodyText
    {
        private string? _defaultAuthorName;

        public BlogPostsPagedBase(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the main body rich-text content
        /// </summary>
        public RichTextValue? BodyText => this.GetRichText("bodyText");

        /// <summary>
        /// Gets a reference to the root blog node
        /// </summary>
        [JsonIgnore]
        public BlogListing? BlogRoot => this.AncestorOrSelf<BlogListing>();

        /// <summary>
        /// Gets the text shown when there are no posts
        /// </summary>
        public RichTextValue NoResultsText => this.BlogRoot?.GetRichText("noResultsText") ?? new RichTextValue("Sorry, there are no results");

        /// <summary>
        /// Gets the global content blocks inherited from the blog root node.
        /// </summary>
        public BlockListModel ContentBlocksGlobal => this.Value<BlockListModel>(PhConstants.Content.ContentBlocksGlobal, fallback: Fallback.ToAncestors) ?? BlockListModel.Empty;

        /// <summary>
        /// Gets the default author name when no author has been picked for a post
        /// </summary>
        public string DefaultAuthorName
        {
            get
            {
                _defaultAuthorName ??= this.Value<string>("defaultAuthorName", fallback: Fallback.ToDefaultValue, defaultValue: this.SiteSettings()?.OrganisationName) ?? string.Empty;
                return _defaultAuthorName ?? string.Empty;
            }
        }
    }
}