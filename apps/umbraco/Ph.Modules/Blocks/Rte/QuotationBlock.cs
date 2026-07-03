using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Rte
{
    /// <summary>
    /// Represents a large image banner block
    /// </summary>
    [PublishedModel("blockRteQuotation")]
    public sealed class QuotationBlock : BlockBase
    {
        public QuotationBlock(BlockListItemExtended block) : base(block)
        {
            Quotation = block.Content.Value<string>("quotation");
            Author = block.Content.Value<string>("author");
        }

        public string? Quotation { get; set; }
        public string? Author { get; set; }
    }
}