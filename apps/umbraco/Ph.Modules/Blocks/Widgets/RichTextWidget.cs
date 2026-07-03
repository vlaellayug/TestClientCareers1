using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Ph.Video.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Widgets
{
    /// <summary>
    /// A rich text element with optional side image
    /// </summary>
    [PublishedModel("widgetRichText")]
    public sealed class RichTextWidget : WidgetBase
    {
        public RichTextWidget(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the image, if present
        /// </summary>
        [Required]
        [Crop(CropSize.Portrait_576x658, CropDevice.Desktop)]
        [Crop(CropSize.Portrait_343x392, CropDevice.Mobile)]
        public MediaWithCrops? Image => this.Value<MediaWithCrops>(PhConstants.Content.Image);

        /// <summary>
        /// Gets any optional video URL.
        /// </summary>
        public string? VideoUrl => this.Value<VideoResult>(PhConstants.Content.VideoUrl, fallback: Fallback.ToLanguage)?.EmbedUrl;

        /// <summary>
        /// Gets any optional link.
        /// </summary>
        public EnhancedLink? Link => this.Value<EnhancedLink>(PhConstants.Content.Link);

        /// <summary>
        /// Gets whether to reverse the layout using flex-row-reverse
        /// </summary>
        public bool ReverseLayout => this.Value<bool>(PhConstants.Content.ReverseLayout);

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor => this.Value<string>(PhConstants.Content.BackgroundColor);

        /// <summary>
        /// Get the content alignment layout
        /// </summary>
        [JsonIgnore]
        public override string? ContentAlignment { get; set; }
    }
}