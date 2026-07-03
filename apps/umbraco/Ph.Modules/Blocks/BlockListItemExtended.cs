using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// Represents a block list item with extended properties, including a flag to say if personalised
    /// </summary>
    public class BlockListItemExtended : BlockListItem
    {
        /// <summary>
        /// Creates a new instance of the <see cref="BlockListItemExtended"/> class from published content
        /// </summary>
        public BlockListItemExtended(Udi contentUdi, IPublishedElement content, Udi settingsUdi, IPublishedElement settings) : base(contentUdi, content, settingsUdi, settings)
        {
        }

        /// <summary>
        /// Creates a new instance of the <see cref="BlockListItemExtended"/> class from a block list item
        /// </summary>
        public BlockListItemExtended(BlockListItem item)
        : this(item.ContentUdi, item.Content, item.SettingsUdi, item.Settings)
        {
        }

        /// <summary>
        /// Creates a new instance of the <see cref="BlockListItemExtended"/> class from a block list item, which may be null
        /// </summary>
        public static BlockListItemExtended? From(BlockListItem? item)
        {
            if (item == null)
            {
                return null;
            }

            return new BlockListItemExtended(item);
        }

        /// <summary>
        /// Gets or sets whether the block is personalised
        /// </summary>
        public bool Personalised { get; set; }
    }
}
