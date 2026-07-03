using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Ph.Video.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// Represents a large image banner block
    /// </summary>
    [PublishedModel("blockBannerImage")]
    public sealed class BannerBlock : IntroTextBlockBase
    {
        public BannerBlock(BlockListItemExtended block) : base(block)
        {
            Image = block.Content.Value<MediaWithCrops>(PhConstants.Content.Image);
            VideoUrl = block.Content.Value<VideoResult>(PhConstants.Content.VideoUrl)?.EmbedUrl;
            BackgroundColor = block.Content.Value<string>(PhConstants.Content.BackgroundColor);
        }

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor { get; private set; }

        /// <summary>
        /// Gets any optional video URL
        /// </summary>
        public string? VideoUrl { get; private set; }

        /// <summary>
        /// Get any optional image.
        /// </summary>
        [Required]
        [Crop(CropSize.Wide_1216x516, CropDevice.Desktop)]
        [Crop(CropSize.Wide_343x146, CropDevice.Mobile)]
        public MediaWithCrops? Image { get; private set; }
    }
}