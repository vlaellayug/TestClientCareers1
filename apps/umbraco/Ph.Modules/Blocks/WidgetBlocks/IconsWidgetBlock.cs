using Ph.Modules.Blocks.Widgets;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.WidgetBlocks
{
    /// <summary>
    /// A block that contains multiple icons
    /// </summary>
    [PublishedModel("blockIconsWidget")]
    public sealed class IconsWidgetBlock : WidgetBlockBase<IconsWidget>
    {
        public IconsWidgetBlock(BlockListItemExtended block) : base(block)
        {
        }
    }
}