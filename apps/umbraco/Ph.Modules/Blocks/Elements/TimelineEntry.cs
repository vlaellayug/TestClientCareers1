using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// An individual entry within a timeline. See <see cref="TimelineBlock"/>.
    /// </summary>
    [PublishedModel("itemTimelineEntry")]
    public sealed class TimelineEntry : ElementBase
    {
        public TimelineEntry(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            this.Heading = content.Value<string>(PhConstants.Content.Heading) ?? string.Empty;
            this.Image = content.Value<MediaWithCrops>(PhConstants.Content.Image);
            this.Text = content.Value<string>(PhConstants.Content.Text) ?? string.Empty;
            this.Title = content.Value<string>("title") ?? string.Empty;
            this.Link = content.Value<Link>(PhConstants.Content.Link);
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
        /// Gets the timeline title
        /// </summary>
        [Required]
        public string Title { get; private set; }

        /// <summary>
        /// Gets the plain text.
        /// </summary>
        [Required]
        public string Text { get; private set; }

        /// <summary>
        /// Get any optional link
        /// </summary>
        public Link? Link { get; private set; }

    }
}