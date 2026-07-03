using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// Gets the selected widget content - used for selecting Widgets from the Widgets content folder
    /// </summary>
    /// <remarks>
    /// The picker points the published content that represents the picked content
    /// </remarks>
    public sealed class WidgetPicker
    {
        /// <summary>
        /// Instantiate the widget picker from a block
        /// </summary>
        /// <param name="block">The block</param>
        /// <param name="alias">The property alias that contains the picked content - defaults to 'widget'</param>
        public WidgetPicker(BlockListItem block, string alias = "widget")
        {
            this.Widget = block.Content.Value<IPublishedContent>(alias);
        }

        /// <summary>
        /// Instantiate the widget picker from published content
        /// </summary>
        /// <param name="content">The content</param>
        /// <param name="alias">The property alias that contains the picked content - defaults to 'widget'</param>
        public WidgetPicker(IPublishedElement content, string alias = "widget")
        {
            if (content != null)
            {
                this.Widget = content.Value<IPublishedContent>(alias);
            }
        }

        /// <summary>
        /// Gets a reference to the selected content
        /// </summary>
        public IPublishedContent? Widget { get; private set; }

        /// <summary>
        /// Gets whether a widget has been selected
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Widget))]
        [JsonIgnore]
        public bool HasWidget => this.Widget != null;
    }
}