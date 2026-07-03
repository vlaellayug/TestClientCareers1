using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A block that contains many <see cref="TimelineEntry"/> items.
    /// </summary>
    [PublishedModel("blockTimeline")]
    public sealed class TimelineBlock : IntroTextBlockBase
    {
        public TimelineBlock(BlockListItemExtended block) : base(block)
        {
            Entries = block.ToElementsOf<TimelineEntry>("entries");
        }

        /// <summary>
        /// Gets the individual timeline entry items
        /// </summary>
        public IEnumerable<TimelineEntry> Entries { get; private set; }
    }
}