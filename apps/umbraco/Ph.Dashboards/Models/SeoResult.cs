using Newtonsoft.Json;

namespace Ph.Dashboards.Models
{
    public sealed class SeoResult
    {
        [JsonProperty("title")]
        public string Title { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string Description { get; set; } = string.Empty;

        [JsonProperty("url")]
        public string Url { get; set; } = string.Empty;

        [JsonProperty("imageUrl")]
        public string ImageUrl { get; set; } = string.Empty;

        [JsonProperty("shareImageUrl")]
        public string ShareImageUrl { get; set; } = string.Empty;

        [JsonProperty("shareImageId")]
        public int? ShareImageId { get; set; }

        /// <summary>
        /// Gets whether we are using a fallback image
        /// </summary>
        [JsonProperty("shareFallback")]
        public bool ShareFallback { get; set; }
    }
}
