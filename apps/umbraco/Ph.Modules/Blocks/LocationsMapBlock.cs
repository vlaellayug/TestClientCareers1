using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Ph.ContentBlocks.Elements;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// Renders a set of map locations as pins on an interactive map.
    /// </summary>
    [PublishedModel("blockLocationsMap")]
    public sealed class LocationsMapBlock : IntroTextBlockBase
    {
        public LocationsMapBlock(BlockListItemExtended block) : base(block)
        {
            Locations = block.ToElementsOf<MapLocation>("locations");
        }

        /// <summary>
        /// Pins to render on the map.
        /// </summary>
        [Required]
        public IEnumerable<MapLocation> Locations { get; private set; }

        /// <summary>
        /// Get the content alignment layout
        /// </summary>
        [JsonIgnore]
        public override string? ContentAlignment { get; set; }
    }
}
