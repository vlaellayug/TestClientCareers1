using Ph.BasePackage.Core;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Blocks.Widgets;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.WidgetBlocks
{
    /// <summary>
    /// A block that contains FAQ questions / answers
    /// </summary>
    [PublishedModel("blockFAQWidget")]
    public sealed class FaqWidgetBlock : WidgetBlockBase<FaqWidget>, IAnchorId
    {
        public FaqWidgetBlock(BlockListItemExtended block) : base(block)
        {
        }
    }
}