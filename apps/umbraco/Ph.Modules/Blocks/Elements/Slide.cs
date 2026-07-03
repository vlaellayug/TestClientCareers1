using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Ph.Video.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// An individual slide that can be contained within a carousel. See <see cref="CarouselBlock"/>
    /// </summary>
    [PublishedModel("itemSlide")]
    public sealed class Slide : ElementBase
    {
        public Slide(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            this.Heading = content.Value<string>(PhConstants.Content.Heading) ?? "";
            this.Image = content.Value<MediaWithCrops>(PhConstants.Content.Image);
            this.Text = content.Value<string>(PhConstants.Content.Text);
            this.VideoUrl = content.Value<VideoResult>(PhConstants.Content.VideoUrl)?.EmbedUrl;
            this.PlayInPlace = content.Value<bool>("playInPlace");
        }

        /// <summary>
        /// Gets the heading, if present
        /// </summary>
        [Required]
        public string Heading { get; private set; }

        /// <summary>
        /// Gets the image, if present
        /// </summary>
        [Required]
        [Crop(CropSize.Summary_384x256, CropDevice.Desktop)]
        [Crop(CropSize.Summary_344x229, CropDevice.Mobile)]
        public MediaWithCrops? Image { get; private set; }

        /// <summary>
        /// Gets the plain text
        /// </summary>
        public string? Text { get; private set; }

        /// <summary>
        /// Gets the link
        /// </summary>
        public Link? Link => this.Value<Link>(PhConstants.Content.Link);

        /// <summary>
        /// Gets the optional video URL
        /// </summary>
        public string? VideoUrl { get; private set; }

        /// <summary>
        /// Gets the play in place layout option
        /// </summary>
        public bool PlayInPlace { get; private set; }
    }
}