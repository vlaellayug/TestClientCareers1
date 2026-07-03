using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.Video.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Blog
{
    /// <summary>
    /// An video embed element
    /// </summary>
    [PublishedModel("blogEmbedVideoBlock")]
    public sealed class BlogEmbedVideoBlock : BlockBase
    {
        public BlogEmbedVideoBlock(BlockListItemExtended block) : base(block)
        {
            this.Title = block.Content.Value<string>(PhConstants.Content.Heading) ?? string.Empty;
            this.VideoUrl = block.Content.Value<VideoResult>(PhConstants.Content.VideoUrl)?.EmbedUrl ?? string.Empty;
        }

        [Required]
        public string Title { get; private set; }

        /// <summary>
        /// Gets any optional video URL.
        /// </summary>
        [Required]
        public string VideoUrl { get; private set; }
    }
}
