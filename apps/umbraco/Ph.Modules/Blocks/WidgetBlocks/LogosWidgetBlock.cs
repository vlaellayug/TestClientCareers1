using Ph.Modules.Blocks.Widgets;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.WidgetBlocks
{
    /// <summary>
    /// A block that contains multiple image logos that can vary in size and ratio
    /// </summary>
    [PublishedModel("blockLogosWidget")]
    public sealed class LogosWidgetBlock : WidgetBlockBase<LogosWidget>
    {
        public LogosWidgetBlock(BlockListItemExtended block) : base(block)
        {
        }
    }
}