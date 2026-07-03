using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// Displays an iFrame block
    /// </summary>
    [PublishedModel("blockIFrameEmbed")]
    public sealed class IFrameEmbedBlock : BlockBase
    {
        public IFrameEmbedBlock(BlockListItemExtended block) : base(block)
        {
            this.IFrameUrl = block.Content.Value<string>("iframeURL") ?? string.Empty;
            this.FullWidth = block.Content.Value<bool>("fullWidth");
            this.Height = block.Content.Value<int>("height", fallback: Fallback.ToDefaultValue, defaultValue: 1000);
            this.Title = block.Content.Value<string>("iframeTitle");
        }

        /// <summary>
        /// Gets the IFrame URL
        /// </summary>
        [Required]
        public string IFrameUrl { get; private set; }

        /// <summary>
        /// Gets whether the iFrame should be displayed in full-width mode
        /// </summary>
        public bool FullWidth { get; private set; }

        /// <summary>
        /// Gets the height the iFrame should be set at (defaults to 1000)
        /// </summary>
        public int Height { get; private set; }

        /// <summary>
        /// Gets the title for the iFrame
        /// </summary>
        public string? Title { get; private set; }
    }
}