using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    /// <summary>
    /// Generic envelope used by every Ashby API response: <c>{ success, results, errors? }</c>.
    /// </summary>
    public sealed class AshbyResponse<T>
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("results")]
        public T? Results { get; set; }

        [JsonPropertyName("errors")]
        public IReadOnlyList<string>? Errors { get; set; }

        [JsonPropertyName("moreDataAvailable")]
        public bool? MoreDataAvailable { get; set; }

        [JsonPropertyName("nextCursor")]
        public string? NextCursor { get; set; }
    }
}
