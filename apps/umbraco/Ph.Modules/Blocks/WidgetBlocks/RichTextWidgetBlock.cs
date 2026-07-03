using Ph.Modules.Blocks.Widgets;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.WidgetBlocks
{
    /// <summary>
    /// A rich text element with optional side image
    /// </summary>
    [PublishedModel("blockRichTextWidget")]
    public sealed class RichTextWidgetBlock : WidgetBlockBase<RichTextWidget>
    {
        public RichTextWidgetBlock(BlockListItemExtended block) : base(block)
        {
        }
    }
}