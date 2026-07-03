using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// A testimonial / quotation
    /// </summary>
    [PublishedModel("itemTestimonial")]
    public sealed class Testimonial : ElementBase
    {
        public Testimonial(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            Image = content.Value<MediaWithCrops>(PhConstants.Content.Image);
            Author = content.Value<string>("author");
            Title = content.Value<string>("title");
            Quotation = content.Value<string>("quotation") ?? string.Empty;
        }


        /// <summary>
        /// Gets the quotation (as plain text)
        /// </summary>
        [Required]
        public string Quotation { get; private set; }

        /// <summary>
        /// Gets the author name
        /// </summary>
        public string? Author { get; private set; }

        /// <summary>
        /// Get the author's title or role
        /// </summary>
        public string? Title { get; private set; }

        /// <summary>
        /// Gets the testimonial image
        /// </summary>
        [Required]
        [Crop(CropSize.Square_56x56, CropDevice.All)]
        public MediaWithCrops? Image { get; private set; }
    }
}