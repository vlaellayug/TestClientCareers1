using System.Text.Json.Serialization;

namespace Ph.Beamery.Api.Models.Json
{
    /// <summary>
    /// Analytics metrics for Beamery Attract Events.
    /// </summary>
    /// <remarks>
    /// Metrics track the candidate journey through the event funnel:
    /// Prospect → Invited → Registered → Attended
    /// </remarks>
    public class AttractEventMetrics
    {
        /// <summary>
        /// Percentage of registered attendees who actually attended (0.0 to 1.0).
        /// </summary>
        [JsonPropertyName("attendanceRate")]
        public double? AttendanceRate { get; set; }

        /// <summary>Aggregate funnel counts across all event stages.</summary>
        [JsonPropertyName("funnel")]
        public Funnel? Funnel { get; set; }

        /// <summary>Funnel breakdown by segment/category.</summary>
        [JsonPropertyName("funnelList")]
        public Funnellist[]? FunnelList { get; set; }
    }

    /// <summary>
    /// Event conversion funnel showing candidate progression through stages.
    /// </summary>
    /// <remarks>
    /// The funnel tracks: Prospect (awareness) → Invited → Registered → Attended
    /// </remarks>
    public class Funnel
    {
        /// <summary>Number of candidates who attended the event.</summary>
        [JsonPropertyName("attended")]
        public int? Attended { get; set; }

        /// <summary>Number of candidates who were invited to the event.</summary>
        [JsonPropertyName("invited")]
        public int? Invited { get; set; }

        /// <summary>Number of prospects (awareness stage, not yet invited).</summary>
        [JsonPropertyName("prospect")]
        public int? Prospect { get; set; }

        /// <summary>Number of candidates who registered for the event.</summary>
        [JsonPropertyName("registered")]
        public int? Registered { get; set; }
    }

    /// <summary>
    /// Funnel segment for breaking down metrics by category.
    /// </summary>
    public class Funnellist
    {
        /// <summary>Count of candidates in this funnel segment.</summary>
        [JsonPropertyName("count")]
        public int? Count { get; set; }

        /// <summary>Segment identifier.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        /// <summary>Display name for the segment.</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }
}
