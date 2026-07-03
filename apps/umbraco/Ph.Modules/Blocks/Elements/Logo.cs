using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// A logo image element
    /// </summary>
    [PublishedModel("itemLogo")]
    public sealed class Logo : ElementBase
    {
        public Logo(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            this.Heading = content.Value<string>(PhConstants.Content.Heading) ?? string.Empty;
            this.Image = content.Value<MediaWithCrops>(PhConstants.Content.Image);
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
    }
}