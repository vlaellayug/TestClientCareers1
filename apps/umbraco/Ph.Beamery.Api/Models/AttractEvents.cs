using Ph.Beamery.Api.Models.Json;

namespace Ph.Beamery.Api.Models
{
    /// <summary>
    /// Application-level container for event search results with pagination metadata.
    /// </summary>
    /// <remarks>
    /// This is a simplified wrapper used by <c>BeameryEventsService</c> after processing
    /// the raw <see cref="AttractEventList"/> response from the API. It holds the filtered
    /// list of events and result counts.
    /// </remarks>
    public class AttractEvents
    {
        /// <summary>The list of events matching the search criteria.</summary>
        public List<AttractEvent>? AttractEventsList { get; set; }

        /// <summary>Number of results in the current response.</summary>
        public int ResultsCount { get; set; }

        /// <summary>Total number of matching results across all pages.</summary>
        public int TotalResults { get; set; }
    }
}
