using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts;
using Ph.Modules.Extensions;
using Ph.Modules.Locations;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// The locations content block that displays the selected locations
    /// </summary>
    [PublishedModel("blockLocations")]
    public sealed class FeaturedLocationsBlock : IntroTextBlockBase, IPopulatableContent
    {
        public FeaturedLocationsBlock(BlockListItemExtended block) : base(block)
        {
            Locations = this.ToContentOf<Location>("Locations").Select(x => new LocationSummary(x));
            ColumnLayout = block.Content.Value<int>("columnLayout", defaultValue: 2, fallback: Fallback.ToDefaultValue);
        }

        /// <summary>
        /// Gets the number of columns to be used for layout in the featured locations block.
        /// </summary>
        public int ColumnLayout { get; private set; }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var siteService = serviceProvider.GetRequiredService<ISiteService>();

            LocationListingPage = siteService.GetLocationsPage();

            return Task.CompletedTask;
        }

        public string? LocationListingUrl => this.LocationListingPage?.Url();

        /// <summary>
        /// Gets the selected location pages - could be empty but should never be null.
        /// </summary>
        public IEnumerable<LocationSummary> Locations { get; set; } = [];

        /// <summary>
        /// Gets the location listing page
        /// </summary>
        [JsonIgnore]
        public LocationListing? LocationListingPage { get; set; }

        /// <summary>
        /// Get the content alignment layout
        /// </summary>
        public override string? ContentAlignment => this.Content.Value<string>(PhConstants.Content.ContentAlignment) ?? PhConstants.Content.Left;


    }
}