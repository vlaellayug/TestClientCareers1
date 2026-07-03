using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Blog
{
    /// <summary>
    /// A quotation element
    /// </summary>
    [PublishedModel("blogQuotationBlock")]
    public sealed class BlogQuotationBlock : BlockBase
    {
        public BlogQuotationBlock(BlockListItemExtended block) : base(block)
        {
            this.Text = this.Content.Value<string>("text");
            this.AuthorCited = this.Content.Value<string>("authorCited");
        }

        /// <summary>
        /// Gets the plain text. />
        /// </summary>
        public string? Text { get; private set; }

        /// <summary>
        /// Gets the cited author name
        /// </summary>
        public string? AuthorCited { get; private set; }
    }
}
