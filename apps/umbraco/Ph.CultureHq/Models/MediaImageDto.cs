using System.Text.Json.Serialization;

namespace Ph.CultureHq.Models
{
    /// <summary>
    /// The wire representation of a single gallery image.
    /// </summary>
    public sealed class MediaImageDto
    {
        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        [JsonPropertyName("caption")]
        public string? Caption { get; set; }
    }
}
