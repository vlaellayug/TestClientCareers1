using Ph.ContentBlocks.Elements;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.DataProtection
{
    /// <summary>
    /// The Data Protection Page with content blocks
    /// </summary>
    public sealed class DataProtectionPage : StandardContentWithBlocksModelBase
    {
        public DataProtectionPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the title
        /// </summary>
        public string? Title => this.Value<string>("title");

        /// <summary>
        /// Gets the description
        /// </summary>
        public string? Description => this.Value<string>("description");

        /// <summary>
        /// Gets the nested content element blocks that make up the data protection page section
        /// </summary>
        public IEnumerable<DataProtectionSection> DataTypes => this.Value<BlockListModel>("dataTypes")?.ToElementsOf<DataProtectionSection>() ?? [];
    }
}