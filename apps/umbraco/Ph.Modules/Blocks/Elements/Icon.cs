using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// An icon element
    /// </summary>
    [PublishedModel("itemIcon")]
    public sealed class Icon : ElementBase
    {
        public Icon(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            if (content != null)
            {
                this.Text = content.Value<string>(PhConstants.Content.Text);
                this.Link = content.Value<Link>(PhConstants.Content.Link);
                this.Image = content.Value<MediaWithCrops>(PhConstants.Content.Image);
                this.Heading = content.Value<string>(PhConstants.Content.Heading) ?? string.Empty;
            }
            else
            {
                Heading = string.Empty;
            }
        }

        /// <summary>
        /// Gets the heading, if present
        /// </summary>
        [Required]
        public string Heading { get; private set; }

        /// <summary>
        /// Gets the text
        /// </summary>
        public string? Text { get; private set; }

        /// <summary>
        /// Gets the link
        /// </summary>
        public Link? Link { get; private set; }

        [Crop(CropSize.Square_576x576, CropDevice.Desktop, CropLayout.TwoColumn)]
        [Crop(CropSize.Square_343x343, CropDevice.Desktop, CropLayout.ThreeColumn)]
        [Crop(CropSize.Square_343x343, CropDevice.Desktop, CropLayout.FourColumn)]
        [Crop(CropSize.Square_343x343, CropDevice.Mobile)]
        public MediaWithCrops? Image { get; private set; }
    }
}