using System.Text.Json.Serialization;

namespace Ph.Beamery.Api.Models.Json
{
    /// <summary>
    /// Paginated response from the Beamery Attract Events search API.
    /// </summary>
    /// <remarks>
    /// This DTO maps directly to the JSON response from <c>/attractEvents/search</c>.
    /// Use <see cref="ResultCount"/> and <see cref="TotalCount"/> for pagination UI.
    /// </remarks>
    public class AttractEventList
    {
        /// <summary>Array of events matching the search criteria for this page.</summary>
        [JsonPropertyName("data")]
        public AttractEvent[]? Data { get; set; }

        /// <summary>Total count of deleted events (for administrative purposes).</summary>
        [JsonPropertyName("deleted_total_count")]
        public int? DeletedTotalCount { get; set; }

        /// <summary>Aggregate metrics across all matching events.</summary>
        [JsonPropertyName("metrics")]
        public AttractEventMetrics? Metrics { get; set; }

        /// <summary>Number of events returned in this page.</summary>
        [JsonPropertyName("result_count")]
        public int ResultCount { get; set; }

        /// <summary>Total number of events matching the search across all pages.</summary>
        [JsonPropertyName("total_count")]
        public int TotalCount { get; set; }
    }
}