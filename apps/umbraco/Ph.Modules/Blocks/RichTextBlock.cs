using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Ph.Video.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A rich text element with side image
    /// </summary>
    [PublishedModel("blockRichText")]
    public sealed class RichTextBlock : IntroTextBlockBase
    {
        public RichTextBlock(BlockListItemExtended block) : base(block)
        {
            Link = block.Content.Value<EnhancedLink>(PhConstants.Content.Link);
            Image = block.Content.Value<MediaWithCrops>(PhConstants.Content.Image);
            VideoUrl = block.Content.Value<VideoResult>(PhConstants.Content.VideoUrl)?.EmbedUrl;
            ReverseLayout = block.Content.Value<bool>(PhConstants.Content.ReverseLayout);
            BackgroundColor = block.Content.Value<string>(PhConstants.Content.BackgroundColor);
        }

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor { get; private set; }

        /// <summary>
        /// Get any optional link.
        /// </summary>
        public EnhancedLink? Link { get; private set; }

        /// <summary>
        /// Gets any optional video URL.
        /// </summary>
        public string? VideoUrl { get; private set; }

        /// <summary>
        /// Gets whether to reverse the layout using flex-row-reverse.
        /// </summary>
        public bool ReverseLayout { get; private set; }

        /// <summary>
        /// Gets the mandatory image.
        /// </summary>
        [Required]
        [Crop(CropSize.Portrait_576x658, CropDevice.Desktop)]
        [Crop(CropSize.Portrait_343x392, CropDevice.Mobile)]
        public MediaWithCrops? Image { get; private set; }

        /// <summary>
        /// Get the content alignment layout
        /// </summary>
        [JsonIgnore]
        public override string? ContentAlignment { get; set; }
    }
}