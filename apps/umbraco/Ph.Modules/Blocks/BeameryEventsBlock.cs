using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// These are the upcoming events by default, but can also be filtered by category and location
    /// </summary>
    [PublishedModel("blockBeameryEvents")]
    public sealed class BeameryEventsBlock : IntroTextBlockBase, IPopulatableContent
    {
        public BeameryEventsBlock(BlockListItemExtended block) : base(block)
        {
            this.Heading = block.Content.Value<IHtmlEncodedString>(PhConstants.Content.Heading) ?? EmptyHtmlEncodedString.Value;
            this.LocationsFilter = block.Content.Value<IEnumerable<string>>("locations");
            this.TypesFilter = block.Content.Value<IEnumerable<string>>("types");
            this.CategoriesFilter = block.Content.Value<IEnumerable<string>>("categories");
            this.LinkText = block.Content.Value<string>("linkText");
        }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var siteService = serviceProvider.GetRequiredService<ISiteService>();

            EventListingNode = siteService.GetBeameryEventsPage();

            LinkUrl = EventListingNode?.Url() ?? "#";

            return Task.CompletedTask;
        }

        /// <summary>
        /// Gets the location filter string value
        /// </summary>
        public IEnumerable<string>? LocationsFilter { get; private set; }

        /// <summary>
        /// Gets the event type filter string value
        /// </summary>
        public IEnumerable<string>? TypesFilter { get; private set; }

        /// <summary>
        /// Gets the categproes filter string value
        /// </summary>
        public IEnumerable<string>? CategoriesFilter { get; private set; }

        /// <summary>
        /// Gets the text shown in the link
        /// </summary>
        public string? LinkText { get; internal set; }

        /// <summary>
        /// Gets the URL to link to show more events
        /// </summary>
        public string LinkUrl { get; internal set; } = "#";

        /// <summary>
        /// Gets the maximum number of events to show
        /// </summary>
        public int MaxEvents => 3;

        /// <summary>
        /// Gets the root event listing node
        /// </summary>
        [JsonIgnore]
        public IPublishedContent? EventListingNode { get; internal set; }
    }
}