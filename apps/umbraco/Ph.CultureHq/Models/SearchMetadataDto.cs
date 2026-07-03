using System.Text.Json.Serialization;

namespace Ph.CultureHq.Models
{
    /// <summary>
    /// Metadata describing how the supplied query was applied (<c>none</c>,
    /// <c>ai_rerank</c>, or <c>keyword_fallback</c>).
    /// </summary>
    public sealed class SearchMetadataDto
    {
        [JsonPropertyName("query")]
        public string? Query { get; set; }

        [JsonPropertyName("mode")]
        public string Mode { get; set; } = "none";
    }
}
