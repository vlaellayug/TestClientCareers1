using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.BasePackage.Core;
using Ph.ContentBlocks.ContentRepository;
using Ph.Modules.Blocks.ContentRepository;
using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A block that contains many <see cref="FactCard"/> elements
    /// </summary>
    [PublishedModel("blockFacts")]
    public sealed class FactsBlock : IntroTextBlockBase
    {
        public FactsBlock(BlockListItemExtended block) : base(block)
        {
            Facts = block.Content.Value<IEnumerable<IPublishedContent>>("items")?.Cast<FactCard>();
            Link = block.Content.Value<EnhancedLink>(PhConstants.Content.Link);
        }

        /// <summary>
        /// Gets the facts
        /// </summary>
        [Required]
        public IEnumerable<FactCard>? Facts { get; private set; }

        /// <summary>
        /// Get any optional link.
        /// </summary>
        public EnhancedLink? Link { get; private set; }
    }
}