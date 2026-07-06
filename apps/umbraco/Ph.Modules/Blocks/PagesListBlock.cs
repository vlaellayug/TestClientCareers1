using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// Used to display a list of selected pages
    /// </summary>
    [PublishedModel("blockPagesList")]
    public class PagesListBlock : IntroTextBlockBase
    {
        public PagesListBlock(BlockListItemExtended block) : base(block)
        {
            SelectedPages = block.Content.Value<IEnumerable<IPublishedContent>>("pages")?.Cast<StandardContentModelBase>().Select(x => new PageSummary(x)) ?? [];
            ColumnLayout = block.Content.Value<int>("columnLayout", defaultValue: 2, fallback: Fallback.ToDefaultValue);
        }

        /// <summary>
        /// Gets the number of columns to be used for layout in the pages list block.
        /// </summary>
        public int ColumnLayout { get; private set; }

        /// <summary>
        /// Gets the selected pages
        /// </summary>
        public IEnumerable<PageSummary> SelectedPages { get; private set; } = [];
    }
}
