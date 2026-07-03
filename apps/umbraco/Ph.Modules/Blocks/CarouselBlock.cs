using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.BasePackage.Core;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A block that contains many <see cref="Slide"/> items
    /// </summary>
    [PublishedModel("blockCarousel")]
    public sealed class CarouselBlock : IntroTextBlockBase
    {
        public CarouselBlock(BlockListItemExtended block) : base(block)
        {
            Slides = block.ToElementsOf<Slide>("slides");
            DisplayAsPortrait = block.Content.Value<bool>("displayAsPortrait");
            BackgroundColor = block.Content.Value<string>(PhConstants.Content.BackgroundColor);
        }

        /// <summary>
        /// Gets the slides
        /// </summary>
        [Required]
        public IEnumerable<Slide> Slides { get; private set; }

        /// <summary>
        /// Get any optional link.
        /// </summary>
        public EnhancedLink? Link => this.Content.Value<EnhancedLink>(PhConstants.Content.Link);

        /// <summary>
        /// Gets the display as portrait layout option
        /// </summary>
        public bool DisplayAsPortrait { get; private set; }

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor { get; private set; }
    }
}