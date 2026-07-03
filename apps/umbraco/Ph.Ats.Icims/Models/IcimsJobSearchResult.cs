using System.Text.Json.Serialization;

namespace Ph.Ats.Icims.Models
{
    /// <summary>
    /// Response payload from <c>GET {Base_URL}/search/portals/Careers</c>.
    /// Contains the lightweight list of currently-published jobs that the import pipeline
    /// then enriches with a second call to <c>GET {Base_URL}/jobs/{id}</c>.
    /// </summary>
    public sealed class IcimsJobSearchResponse
    {
        [JsonPropertyName("searchResults")]
        public List<IcimsJobSearchResult> SearchResults { get; set; } = [];
    }

    /// <summary>
    /// A single search-result entry from the iCIMS portal search.
    /// </summary>
    public sealed class IcimsJobSearchResult
    {
        /// <summary>The iCIMS job id (e.g. <c>10349</c>).</summary>
        [JsonPropertyName("id")]
        public long Id { get; set; }

        /// <summary>The candidate-facing portal URL for the job posting.</summary>
        [JsonPropertyName("portalUrl")]
        public string? PortalUrl { get; set; }

        /// <summary>The canonical iCIMS self-link for this portal posting.</summary>
        [JsonPropertyName("self")]
        public string? Self { get; set; }

        /// <summary>
        /// Last-updated timestamp. iCIMS emits this as <c>"yyyy-MM-dd hh:mm tt"</c>
        /// (e.g. <c>"2025-04-30 08:05 AM"</c>); the <see cref="IcimsDateTimeOffsetConverter"/>
        /// parses it (assumed UTC) on read.
        /// </summary>
        [JsonPropertyName("updatedDate")]
        [JsonConverter(typeof(IcimsDateTimeOffsetConverter))]
        public DateTimeOffset? UpdatedDate { get; set; }
    }
}
