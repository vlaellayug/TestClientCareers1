using Ph.Video.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Rte
{
    /// <summary>
    /// Represents a large image banner block
    /// </summary>
    [PublishedModel("blockRteEmbedVideo")]
    public sealed class EmbedVideoBlock : BlockBase
    {
        public EmbedVideoBlock(BlockListItemExtended block) : base(block)
        {
            Url = block.Content.Value<VideoResult>("url")?.EmbedUrl;
        }

        public string? Url { get; set; }
    }
}