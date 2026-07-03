using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Blocks.Blog
{
    /// <summary>
    /// A block to allow embedded HTML
    /// </summary>
    [PublishedModel("blogEmbedHtmlBlock")]
    public sealed class BlogEmbedHtmlBlock : BlockBase
    {
        public BlogEmbedHtmlBlock(BlockListItemExtended block) : base(block)
        {
            this.Title = block.Content.Value<string>(PhConstants.Content.Heading) ?? string.Empty;
        }

        [Required]
        public string Title { get; private set; }

        /// <summary>
        /// Gets the embedded HTML
        /// </summary>
        [Required]
        public IHtmlEncodedString Html
        {
            get
            {
                var html = this.Content.Value<string>("html");

                if (html.IsNullOrWhiteSpace() == false)
                {
                    return new HtmlEncodedString(html);
                }

                return EmptyHtmlEncodedString.Value;
            }
        }
    }
}
