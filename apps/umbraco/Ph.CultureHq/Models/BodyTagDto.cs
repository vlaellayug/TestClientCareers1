using System.Text.Json.Serialization;

namespace Ph.CultureHq.Models
{
    /// <summary>
    /// The wire representation of a structured body tag.
    /// </summary>
    public sealed class BodyTagDto
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("entityId")]
        public string? EntityId { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }
}
