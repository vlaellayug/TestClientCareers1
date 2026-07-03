using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Widgets
{
    /// <summary>
    /// A block that contains multiple icons
    /// </summary>
    [PublishedModel("widgetIcons")]
    public sealed class IconsWidget : WidgetBase
    {
        public IconsWidget(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the icon elements
        /// </summary>
        [Required]
        public IEnumerable<Icon> Icons => this.Value<BlockListModel>("icons")?.ToElementsOf<Icon>() ?? [];

        /// <summary>
        /// Gets the number of columns to be used for layout in the icons widget block.
        /// </summary>
        public int ColumnLayout => this.Value<int>(PhConstants.Content.ColumnLayout, defaultValue: 2, fallback: Fallback.ToDefaultValue);

        /// <summary>
        /// Gets the display size of the icons.
        /// </summary>
        public string? IconSize => this.Value<string>("iconSize");

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor => this.Value<string>(PhConstants.Content.BackgroundColor);
    }
}