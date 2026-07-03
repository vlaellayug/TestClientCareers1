using System.Text.Json.Serialization;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A full width image and text element with optional side image
    /// </summary>
    [PublishedModel("blockFullWidthImage")]
    public sealed class FullWidthImageBlock : IntroTextBlockBase
    {
        public FullWidthImageBlock(BlockListItemExtended block) : base(block)
        {        
        }

        /// <summary>
        /// Get any optional link.
        /// </summary>
        public EnhancedLink? Link => this.Content.Value<EnhancedLink>(PhConstants.Content.Link);

        /// <summary>
        /// Gets whether to reverse the layout using flex-row-reverse.
        /// </summary>
        public bool ReverseLayout => this.Content.Value<bool>(PhConstants.Content.ReverseLayout);

        /// <summary>
        /// Gets the side image.
        /// </summary>
        [Crop(CropSize.Portrait_576x658, CropDevice.Desktop)]
        [Crop(CropSize.Portrait_343x392, CropDevice.Mobile)]
        public MediaWithCrops? Image => this.Content.Value<MediaWithCrops>(PhConstants.Content.Image);

        /// <summary>
        /// Gets the background image, if present
        /// </summary>
        [Crop(CropSize.Mast_1440x800, CropDevice.Desktop)]
        [Crop(CropSize.Portrait_375x706, CropDevice.Mobile)]
        public MediaWithCrops? BackgroundImage => this.Content.Value<MediaWithCrops>("backgroundImage");

        /// <summary>
        /// Gets the background video, if present
        /// </summary>
        public string? BackgroundVideo => this.Content.Value<MediaWithCrops>("backgroundVideo")?.Url();

        /// <summary>
        /// Gets whether to show the overlay mask on the background image
        /// </summary>
        public bool ImageOverlayMask => this.Content.Value<bool>("imageOverlayMask", fallback: Fallback.ToDefaultValue, defaultValue: false);

        /// <summary>
        /// Get the content alignment layout
        /// </summary>
        [JsonIgnore]
        public override string? ContentAlignment { get; set; }
    }
}