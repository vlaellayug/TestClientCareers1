using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Widgets
{
    /// <summary>
    /// A block that contains multiple image logos that can vary in size and ratio
    /// </summary>
    [PublishedModel("widgetLogos")]
    public sealed class LogosWidget : WidgetBase
    {
        public LogosWidget(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the logo elements
        /// </summary>
        [Required]
        public IEnumerable<Logo> Logos => this.Value<BlockListModel>("logos", fallback: Fallback.ToLanguage)?.ToElementsOf<Logo>() ?? [];

        /// <summary>
        /// Determines whether it will show the logo title for each item
        /// </summary>
        public bool ShowLogoTitle => this.Value<bool>("showLogoTitle");

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor => this.Value<string>(PhConstants.Content.BackgroundColor);
    }
}