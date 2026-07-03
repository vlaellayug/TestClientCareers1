using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A block containing FAQs
    /// </summary>
    [PublishedModel("blockFAQ")]
    public sealed class FaqBlock : IntroTextBlockBase
    {
        public FaqBlock(BlockListItemExtended block) : base(block)
        {
            Questions = block.ToElementsOf<Faq>("questions");
            BackgroundColor = block.Content.Value<string>(PhConstants.Content.BackgroundColor);
        }

        /// <summary>
        /// Gets the questions
        /// </summary>
        [Required]
        public IEnumerable<Faq> Questions { get; private set; }

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor { get; private set; }
    }
}