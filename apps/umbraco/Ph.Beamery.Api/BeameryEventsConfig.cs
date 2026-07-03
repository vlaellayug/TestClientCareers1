namespace Ph.Beamery.Api
{
    /// <summary>
    /// Configuration for Beamery Events integration.
    /// </summary>
    /// <remarks>
    /// These settings control how events are fetched and filtered from the Beamery Attract API.
    /// Configure under <c>PhCreative:Beamery:Events</c> in appsettings.json.
    /// </remarks>
    public sealed class BeameryEventsConfig
    {
        /// <summary>
        /// Gets or sets the custom field name used for event categories.
        /// This field name varies by client and is used to populate category filters.
        /// </summary>
        /// <remarks>
        /// The value should match the custom field name configured in Beamery Attract.
        /// Common values include "event-category", "Event Category", etc.
        /// </remarks>
        public string CategoryFieldName { get; set; } = "event-category";

        /// <summary>
        /// Gets or sets the custom field ID used to filter published events.
        /// </summary>
        /// <remarks>
        /// When set (along with <see cref="PublishedFilterValue"/>), only events
        /// with this custom field matching the specified value are returned.
        /// Set to "N/A" or empty to disable this filter.
        /// </remarks>
        public string? PublishedFilterKey { get; set; }

        /// <summary>
        /// Gets or sets the custom field value that indicates an event is published.
        /// </summary>
        /// <remarks>
        /// Used in conjunction with <see cref="PublishedFilterKey"/> to filter
        /// only published events from the Beamery API.
        /// </remarks>
        public string? PublishedFilterValue { get; set; }

        /// <summary>
        /// Gets or sets whether to show all events regardless of filtering.
        /// </summary>
        /// <remarks>
        /// When true, bypasses the published filter and returns all events.
        /// Useful for debugging. Should be false in production.
        /// </remarks>
        public bool ShowAllEvents { get; set; }
    }
}
