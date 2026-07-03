using Ph.Modules.Blocks.Elements;
using Ph.Modules.Blocks.Widgets;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.WidgetBlocks
{
    /// <summary>
    /// A CTA banner - this is often selected via the <see cref="WidgetPicker"/>
    /// </summary>
    [PublishedModel("blockCTAWidget")]
    public sealed class CallToActionWidgetBlock : WidgetBlockBase<CallToActionWidget>
    {
        public CallToActionWidgetBlock(BlockListItemExtended block) : base(block)
        {
        }
    }
}