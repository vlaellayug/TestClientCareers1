using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Rte
{
    /// <summary>
    /// Represents a large image banner block
    /// </summary>
    [PublishedModel("blockRteEmbedHtml")]
    public sealed class EmbedHtmlBlock : BlockBase
    {
        public EmbedHtmlBlock(BlockListItemExtended block) : base(block)
        {
            Html = block.Content.Value<string>("html");
        }

        public string? Html { get; set; }
    }
}