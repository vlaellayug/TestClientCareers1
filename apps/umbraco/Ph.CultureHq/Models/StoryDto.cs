using System.Text.Json.Serialization;

namespace Ph.CultureHq.Models
{
    /// <summary>
    /// The wire representation of a single CultureHQ story.
    /// </summary>
    /// <remarks>
    /// Word-level transcript timing (<c>transcriptWords</c>) is intentionally not mapped
    /// (v1 requests <c>includeTranscriptWords=false</c>).
    /// </remarks>
    public sealed class StoryDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("createdAt")]
        public DateTimeOffset? CreatedAt { get; set; }

        [JsonPropertyName("updatedAt")]
        public DateTimeOffset? UpdatedAt { get; set; }

        [JsonPropertyName("author")]
        public string? Author { get; set; }

        [JsonPropertyName("campaign")]
        public CampaignDto? Campaign { get; set; }

        [JsonPropertyName("prompt")]
        public string? Prompt { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("transcript")]
        public string? Transcript { get; set; }

        [JsonPropertyName("tags")]
        public List<string> Tags { get; set; } = [];

        [JsonPropertyName("bodyTags")]
        public List<BodyTagDto> BodyTags { get; set; } = [];

        [JsonPropertyName("media")]
        public MediaDto? Media { get; set; }

        [JsonPropertyName("match")]
        public MatchDto? Match { get; set; }
    }
}
