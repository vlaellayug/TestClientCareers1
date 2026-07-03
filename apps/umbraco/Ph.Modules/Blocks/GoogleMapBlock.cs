using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// Displays a Google Map iFrame
    /// </summary>
    [PublishedModel("blockGoogleMap")]
    public sealed class GoogleMapBlock : IntroTextBlockBase
    {
        public GoogleMapBlock(BlockListItemExtended block) : base(block)
        {
            MapUrl = block.Content.Value<string>("mapURL") ?? string.Empty;
        }

        /// <summary>
        /// Gets the map URL
        /// </summary>
        [Required]
        public string MapUrl { get; private set; }
    }
}