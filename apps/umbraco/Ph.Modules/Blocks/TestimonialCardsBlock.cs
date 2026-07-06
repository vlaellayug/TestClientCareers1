using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.ContentBlocks.ContentRepository;
using Ph.Modules.Blocks.ContentRepository;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A block that contains many <see cref="TestimonialCard"/> elements
    /// </summary>
    [PublishedModel("blockTestimonialCards")]
    public sealed class TestimonialCardsBlock : IntroTextBlockBase
    {
        public TestimonialCardsBlock(BlockListItemExtended block) : base(block)
        {
            Testimonials = block.Content.Value<IEnumerable<IPublishedContent>>("testimonials")?.Cast<TestimonialCard>();
            ReverseLayout = block.Content.Value<bool>(PhConstants.Content.ReverseLayout);
            BackgroundImage = block.Content.Value<MediaWithCrops>("backgroundImage");
            InvertText = block.Content.Value<bool>("invertText");
        }

        /// <summary>
        /// Gets the testimonials
        /// </summary>
        [Required]
        public IEnumerable<TestimonialCard>? Testimonials { get; private set; }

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
    }
}