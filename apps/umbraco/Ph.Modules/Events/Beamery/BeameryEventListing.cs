using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Events.Beamery
{
    /// <summary>
    /// Strongly-typed content model for Beamery event listing pages in Umbraco.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This model represents the Umbraco content type used for displaying a filterable list of
    /// Beamery events. It extends <see cref="StandardContentWithBlocksModelBase"/> to support
    /// block-based content alongside the event listing.
    /// </para>
    /// <para>
    /// The listing page works in conjunction with <see cref="IBeameryEventsService"/> to fetch
    /// events from the Beamery API, applying filters for location, type, date range, and search terms.
    /// </para>
    /// </remarks>
    public class BeameryEventListing : StandardContentWithBlocksModelBase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BeameryEventListing"/> class.
        /// </summary>
        /// <param name="content">The published content item from Umbraco.</param>
        /// <param name="publishedValueFallback">The fallback service for property value resolution.</param>
        public BeameryEventListing(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the message displayed when no events match the current filter criteria.
        /// </summary>
        /// <value>
        /// An HTML-encoded string containing the no-results message, falling back to the default
        /// language variant if available, or a default message if not configured.
        /// </value>
        public IHtmlEncodedString NoResultsText => this.Value<IHtmlEncodedString>("noResultsText", fallback: Fallback.ToLanguage) ?? new HtmlEncodedString("<p>Sorry, we couldn't find any events that matched your criteria.</p>");
    }
}
