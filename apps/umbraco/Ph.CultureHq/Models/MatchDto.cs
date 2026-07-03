using System.Text.Json.Serialization;

namespace Ph.CultureHq.Models
{
    /// <summary>
    /// Search-relevance metadata returned alongside a story when a query is supplied.
    /// </summary>
    /// <remarks>
    /// Not carried into the stored snapshot; used only to inform the picker's result list.
    /// </remarks>
    public sealed class MatchDto
    {
        [JsonPropertyName("score")]
        public double Score { get; set; }

        [JsonPropertyName("reason")]
        public string? Reason { get; set; }

        [JsonPropertyName("snippet")]
        public string? Snippet { get; set; }
    }
}
