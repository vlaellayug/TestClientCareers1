using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A block that contains many <see cref="Testimonial"/> elements
    /// </summary>
    [PublishedModel("blockTestimonials")]
    public sealed class TestimonialsBlock : IntroTextBlockBase
    {
        public TestimonialsBlock(BlockListItemExtended block) : base(block)
        {
            Testimonials = block.ToElementsOf<Testimonial>("testimonials");
            ReverseLayout = block.Content.Value<bool>(PhConstants.Content.ReverseLayout);
            BackgroundImage = block.Content.Value<MediaWithCrops>("backgroundImage");
            InvertText = block.Content.Value<bool>("invertText");
            BackgroundColor = block.Content.Value<string>(PhConstants.Content.BackgroundColor);
        }

        /// <summary>
        /// Gets the testimonials
        /// </summary>
        [Required]
        public IEnumerable<Testimonial> Testimonials { get; private set; }

        /// <summary>
        /// Gets whether to reverse the layout using flex-row-reverse
        /// </summary>
        public bool ReverseLayout { get; private set; }

        /// <summary>
        /// Gets the optional background image displayed behind the testimonials
        /// </summary>
        public MediaWithCrops? BackgroundImage { get; private set; }

        /// <summary>
        /// Gets whether to invert the text colour to white for use on dark backgrounds
        /// </summary>
        public bool InvertText { get; private set; }

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor { get; private set; }
    }
}