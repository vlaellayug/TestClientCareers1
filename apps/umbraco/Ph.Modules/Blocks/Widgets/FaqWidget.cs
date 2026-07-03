using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Widgets
{
    /// <summary>
    /// A block that contains FAQ questions / answers
    /// </summary>
    [PublishedModel("widgetFAQ")]
    public sealed class FaqWidget : WidgetBase
    {
        public FaqWidget(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the FAQ question elements
        /// </summary>
        public IEnumerable<Faq> Questions => this.Value<BlockListModel>("questions")?.ToElementsOf<Faq>() ?? [];
    }
}