using System.Text.Json.Serialization;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.WidgetBlocks
{
    /// <summary>
    /// A base class for widget blocks
    /// </summary>
    public abstract class WidgetBlockBase<T> : BlockBase where T : IPublishedContent
    {
        public WidgetBlockBase(BlockListItemExtended block) : base(block)
        {
            Widget = block.Content.Value<T>("widget");
        }

        /// <summary>
        /// Gets a reference to the selected content
        /// </summary>
        public T? Widget { get; set; }

        // <summary>
        /// Dark mode is owned by the inner widget (<see cref="WidgetBase.DarkMode"/>);
        /// suppress the block-level copy so it is not serialized twice.
        /// </summary>
        [JsonIgnore]
        public new bool DarkMode => base.DarkMode;
    }
}