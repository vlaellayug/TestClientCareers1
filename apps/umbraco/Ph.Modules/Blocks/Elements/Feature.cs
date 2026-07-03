using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Ph.Video.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// A block that contains a heading, image, text with optional link / video
    /// </summary>
    [PublishedModel("itemFeatureBlock")]
    public sealed class Feature : ElementBase
    {
        public Feature(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            if (content != null)
            {
                this.Heading = content.Value<IHtmlEncodedString>(PhConstants.Content.Heading) ?? EmptyHtmlEncodedString.Value;
                this.Image = content.Value<MediaWithCrops>(PhConstants.Content.Image);
                this.Text = content.Value<string>(PhConstants.Content.Text);
                this.VideoUrl = content.Value<VideoResult>(PhConstants.Content.VideoUrl)?.EmbedUrl;
                this.Link = content.Value<EnhancedLink>(PhConstants.Content.Link);
                this.AnchorId = content.Value<string>(PhConstants.Content.AnchorID);
                this.HideHeading = content.Value<bool>(PhConstants.Content.HideHeading);
            }
            else
            {
                this.Heading = EmptyHtmlEncodedString.Value;
            }
        }

        /// <summary>
        /// Get the heading text
        /// </summary>
        /// <remarks>
        /// This is now HTML encoded string so we can easily swap to headings that contain HTML formattings
        /// </remarks>
        [Required]
        public IHtmlEncodedString Heading { get; private set; }

        [Crop(CropSize.Summary_592x395, CropDevice.Desktop, CropLayout.TwoColumn)]
        [Crop(CropSize.Summary_384x256, CropDevice.Desktop, CropLayout.ThreeColumn)]
        [Crop(CropSize.Summary_280x187, CropDevice.Desktop, CropLayout.FourColumn)]
        [Crop(CropSize.Summary_344x229, CropDevice.Mobile)]
        public MediaWithCrops? Image { get; private set; }

        /// <summary>
        /// Gets the plain text.
        /// </summary>
        public string? Text { get; private set; }

        /// <summary>
        /// Gets the optional video URL
        /// </summary>
        public string? VideoUrl { get; private set; }

        /// <summary>
        /// Get any optional link with its button type.
        /// </summary>
        public EnhancedLink? Link { get; private set; }

        /// <summary>
        /// Gets whether to hide the heading field
        /// </summary>
        public bool HideHeading { get; private set; }

        /// <summary>
        /// Gets any anchor ID text
        /// </summary>
        public string? AnchorId { get; private set; }
    }
}