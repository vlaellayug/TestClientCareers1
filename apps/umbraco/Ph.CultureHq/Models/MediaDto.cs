using System.Text.Json.Serialization;

namespace Ph.CultureHq.Models
{
    /// <summary>
    /// The wire representation of a CultureHQ story's media.
    /// </summary>
    public sealed class MediaDto
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("thumbnailUrl")]
        public string? ThumbnailUrl { get; set; }

        [JsonPropertyName("listThumbnailUrl")]
        public string? ListThumbnailUrl { get; set; }

        [JsonPropertyName("videoUrl")]
        public string? VideoUrl { get; set; }

        [JsonPropertyName("imageUrl")]
        public string? ImageUrl { get; set; }

        [JsonPropertyName("images")]
        public List<MediaImageDto> Images { get; set; } = [];

        [JsonPropertyName("durationSeconds")]
        public double? DurationSeconds { get; set; }

        [JsonPropertyName("width")]
        public int? Width { get; set; }

        [JsonPropertyName("height")]
        public int? Height { get; set; }
    }
}
