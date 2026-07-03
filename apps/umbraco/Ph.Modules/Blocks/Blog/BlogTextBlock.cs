using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Blog
{
    /// <summary>
    /// A rich text element
    /// </summary>
    [PublishedModel("blogTextBlock")]
    public sealed class BlogTextBlock : BlockBase
    {
        public BlogTextBlock(BlockListItemExtended block) : base(block.ContentUdi, block.Content, block.SettingsUdi, block.Settings)
        {
            this.IntroText = block.Content.GetRichText(PhConstants.Content.IntroText);
        }

        /// <summary>
        /// Get any introductory rich text. />
        /// </summary>
        [Required]
        public RichTextValue? IntroText { get; set; }
    }
}
