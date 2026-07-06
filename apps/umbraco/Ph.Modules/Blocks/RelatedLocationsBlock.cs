using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Contracts;
using Ph.Modules.Locations;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// The locations content block that displays the selected locations
    /// </summary>
    [PublishedModel("blockRelatedLocations")]
    public sealed class RelatedLocationsBlock : IntroTextBlockBase, IPopulatableContent
    {
        public RelatedLocationsBlock(BlockListItemExtended block) : base(block)
        {
            OrderAlphabetically = this.Content.Value<bool>("orderAlphabetically");
            Personalise = this.Content.Value<bool>("personalise");
            ColumnLayout = block.Content.Value<int>("columnLayout", defaultValue: 2, fallback: Fallback.ToDefaultValue);
        }

        /// <summary>
        /// Gets the number of columns to be used for layout in the related locations block.
        /// </summary>
        public int ColumnLayout { get; private set; }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var siteService = serviceProvider.GetRequiredService<ISiteService>();
            var umbracoContextAccessor = serviceProvider.GetRequiredService<IUmbracoContextAccessor>();

            if (siteService != null && umbracoContextAccessor != null)
            {
                IEnumerable<Location> locations = [];

                var currentPage = umbracoContextAccessor.GetRequiredUmbracoContext()?.PublishedRequest?.PublishedContent;

                // If the current page is a location and has children we show those
                if (currentPage != null && currentPage.ChildrenCollection().Any(x => x.ContentType.Alias == "location"))
                {
                    locations = currentPage.Children<Location>() ?? []; ;
                }
                else // we show all top-level locations
                {
                    var locationListingPage = siteService.GetLocationsPage();

                    if (locationListingPage == null)
                    {
                        return Task.CompletedTask;
                    }

                    locations = locationListingPage.Children<Location>() ?? [];
                }

                if (OrderAlphabetically)
                {
                    locations = locations.OrderBy(x => x.Name);
                }

                Locations = locations.Select(x => new LocationSummary(x));
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Gets the selected location pages - could be empty but should never be null.
        /// </summary>
        public IEnumerable<LocationSummary> Locations { get; set; } = [];

        /// <summary>
        /// Get whether to order alphabetically when not personalised
        /// </summary>
        public bool OrderAlphabetically { get; internal set; }

        /// <summary>
        /// Get whether editor has selected to personalise this content (it doesn't mean it has been personalised yet)
        /// </summary>
        public bool Personalise { get; internal set; }

        /// <summary>
        /// Get the content alignment layout
        /// </summary>
        public override string? ContentAlignment => this.Content.Value<string>(PhConstants.Content.ContentAlignment) ?? PhConstants.Content.Left;
    }
}