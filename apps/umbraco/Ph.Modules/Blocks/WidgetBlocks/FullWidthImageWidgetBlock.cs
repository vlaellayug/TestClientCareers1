using Ph.Modules.Blocks.Widgets;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.WidgetBlocks
{
    /// <summary>
    /// A full-width image widget
    /// </summary>
    [PublishedModel("blockFullWidthImageWidget")]
    public sealed class FullWidthImageWidgetBlock : WidgetBlockBase<FullWidthImageWidget>
    {
        public FullWidthImageWidgetBlock(BlockListItemExtended block) : base(block)
        {
        }
    }
}