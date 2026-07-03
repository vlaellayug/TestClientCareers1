using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Events.Umbraco
{
    /// <summary>
    /// Represents a listing of events
    /// </summary>
    public class EventListing : StandardContentWithBlocksModelBase
    {
        private EventPostSummary[]? _events;

        public EventListing(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public IEnumerable<EventPostSummary> EventPosts => _events ??= this.Descendants<EventPost>().Select(x => new EventPostSummary(x)).ToArray();

        /// <summary>
        /// Gets the text shown when there are no events
        /// </summary>
        public IHtmlEncodedString NoResultsText => this.Value<IHtmlEncodedString>("noResultsText", fallback: Fallback.ToLanguage) ?? new HtmlEncodedString("<p>Sorry, we couldn't find any events that matched your criteria.</p>");

        /// <summary>
        /// Gets the notice shown when an event has expired
        /// </summary>
        public IHtmlEncodedString? ExpiredEventNotice => this.Value<IHtmlEncodedString>("expiredEventNotice", fallback: Fallback.ToLanguage);
    }
}
