using Ph.BasePackage.Core;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// Base class for block list items
    /// </summary>
    public abstract class BlockBase : BlockListItem, IAnchorId
    {
        public BlockBase(BlockListItemExtended block) : base(block.ContentUdi, block.Content, block.SettingsUdi, block.Settings)
        {
            if (block != null)
            {
                if (block.Content != null)
                {
                    this.AnchorId = block.Content.Value<string>(PhConstants.Content.AnchorID);
                    this.DarkMode = block.Content.Value<bool>(PhConstants.Content.DarkMode);
                }
            }
        }

        public BlockBase(Udi contentUdi, IPublishedElement content, Udi settingsUdi, IPublishedElement settings) : base(contentUdi, content, settingsUdi, settings)
        {
        }

        /// <summary>
        /// Gets any anchor ID text.
        /// </summary>
        public string? AnchorId { get; private set; }

        /// <summary>
        /// Gets whether the block should run in dark mode.
        /// </summary>
        public bool DarkMode { get; private set; }
    }
}