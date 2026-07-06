using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Ph.ContentApi.Contracts;
using Ph.Modules.Events.Umbraco;
using Umbraco.Cms.Core.Dictionary;
using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// These are the upcoming events by default, but can also be filtered by category and location
    /// </summary>
    [PublishedModel("blockEvents")]
    public sealed class EventsBlock : IntroTextBlockBase, IPopulatableContent
    {
        /// <summary>
        /// Gets the maximum number of events to show
        /// </summary>
        public const int MaxEvents = 3;

        public EventsBlock(BlockListItemExtended block) : base(block)
        {
            ColumnLayout = block.Content.Value<int>("columnLayout", defaultValue: 2, fallback: Fallback.ToDefaultValue);
        }

        /// <summary>
        /// Gets the number of columns to be used for layout in the events block.
        /// </summary>
        public int ColumnLayout { get; private set; }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var eventsService = serviceProvider.GetRequiredService<EventsService>();
            var variationContextAccessor = serviceProvider.GetRequiredService<IVariationContextAccessor>();
            var cultureDictionaryFactory = serviceProvider.GetRequiredService<ICultureDictionaryFactory>();

            if (eventsService != null && variationContextAccessor != null)
            {
                EventListingNode = eventsService.EventListingNode;

                if (EventListingNode != null)
                {
                    LinkUrl = EventListingNode.Url();
                    LinkText = Content.Value<string>("linkText") ?? string.Empty;

                    // Set default link text from dictionary if not provided
                    if (string.IsNullOrWhiteSpace(LinkText) && cultureDictionaryFactory != null)
                    {
                        var dict = cultureDictionaryFactory.CreateDictionary();
                        LinkText = dict["View All Events"] ?? "View all events";
                    }

                    var categories = Content.Value<IEnumerable<string>>("categories");

                    var location = Content.Value<string>("location")?.Trim();

                    Events = eventsService.SearchEvents(variationContextAccessor.VariationContext?.Culture, categories: categories, location: location).Take(MaxEvents).Select(x => new EventPostSummary(x));
                }
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Gets the text shown in the link
        /// </summary>
        public string? LinkText { get; internal set; }

        /// <summary>
        /// Gets the URL to link to show more events
        /// </summary>
        public string LinkUrl { get; internal set; } = "#";

        /// <summary>
        /// Gets the events to show
        /// </summary>
        public IEnumerable<EventPostSummary> Events { get; internal set; } = [];

        /// <summary>
        /// Gets the root event listing node
        /// </summary>
        [JsonIgnore]
        public IPublishedContent? EventListingNode { get; internal set; }
    }
}