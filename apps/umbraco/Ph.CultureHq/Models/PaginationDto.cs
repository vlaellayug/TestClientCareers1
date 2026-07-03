using System.Text.Json.Serialization;

namespace Ph.CultureHq.Models
{
    /// <summary>
    /// Cursor pagination metadata.
    /// </summary>
    public sealed class PaginationDto
    {
        [JsonPropertyName("limit")]
        public int Limit { get; set; }

        [JsonPropertyName("nextCursor")]
        public string? NextCursor { get; set; }

        [JsonPropertyName("hasMore")]
        public bool HasMore { get; set; }
    }
}
