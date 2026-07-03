using Ph.BasePackage.Core;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Represents a base class for models that have content blocks in addition to standard properties. See also <seealso cref="StandardContentModelBase"/>
    /// </summary>
    public class StandardContentWithBlocksModelBase : StandardContentModelBase
    {
        public StandardContentWithBlocksModelBase(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        #region Blocks

        /// <summary>
        /// Gets the nested content element blocks that make up the main bulk of the page content
        /// </summary>
        public BlockListModel ContentBlocks => this.Value<BlockListModel>(PhConstants.Content.ContentBlocks) ?? BlockListModel.Empty;

        /// <summary>
        /// Gets the global, recursive content blocks
        /// </summary>
        public BlockListModel ContentBlocksGlobal => this.Value<BlockListModel>(PhConstants.Content.ContentBlocksGlobal, fallback: Fallback.ToAncestors) ?? BlockListModel.Empty;

        #endregion
    }
}
