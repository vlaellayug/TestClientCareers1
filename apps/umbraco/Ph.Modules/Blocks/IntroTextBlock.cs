using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Converters;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A simple rich text intro block with heading
    /// </summary>
    [PublishedModel("blockIntro")]
    public sealed class IntroTextBlock : IntroTextBlockBase
    {
        public IntroTextBlock(BlockListItemExtended block) : base(block)
        {
            if (block != null)
            {
                Link = block.Content.Value<EnhancedLink>(PhConstants.Content.Link);
                BackgroundImage = block.Content.Value<MediaWithCrops>(PhConstants.Content.BackgroundImage);
                BackgroundColor = block.Content.Value<string>(PhConstants.Content.BackgroundColor);
            }
        }

        [Required]
        public override RichTextValue? IntroText => base.IntroText;

        /// <summary>
        /// Get any optional link.
        /// </summary>
        public EnhancedLink? Link { get; private set; }

        /// <summary>
        /// Gets the background image, if present
        /// </summary>
        public MediaWithCrops? BackgroundImage { get; private set; }

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor { get; private set; }
    }
}
