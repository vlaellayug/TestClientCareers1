using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blog
{
    /// <summary>
    /// Represents the folder that contains the blog authors
    /// </summary>
    public sealed class BlogAuthorsFolder : StandardContentModelBase, IHasBodyText
    {
        public BlogAuthorsFolder(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the main body rich-text content
        /// </summary>
        public RichTextValue? BodyText => this.GetRichText("bodyText");

        /// <summary>
        /// Gets the global content blocks inherited from the blog root node.
        /// </summary>
        public BlockListModel ContentBlocksGlobal => this.Value<BlockListModel>(PhConstants.Content.ContentBlocksGlobal, fallback: Fallback.ToAncestors) ?? BlockListModel.Empty;

        /// <summary>
        /// Gets the authors in default order
        /// </summary>
        public IEnumerable<BlogAuthorSummary> Authors => this.Children<BlogAuthor>()?.Select(x => new BlogAuthorSummary(x)) ?? [];
    }
}