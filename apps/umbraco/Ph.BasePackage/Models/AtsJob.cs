using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace Ph.BasePackage.Models
{
    public sealed class AtsJob : BasicJob
    {
        [JsonProperty("reference")]
        [JsonPropertyName("reference")]
        public required string Reference { get; set; }

        [JsonProperty("status")]
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonProperty("visibility")]
        [JsonPropertyName("visibility")]
        public string Visibility { get; set; } = string.Empty;

        [JsonProperty("created")]
        [JsonPropertyName("created")]
        public DateTime? Created { get; set; }

        [JsonProperty("updated")]
        [JsonPropertyName("updated")]
        public DateTime? Updated { get; set; }

        [JsonProperty("location")]
        [JsonPropertyName("location")]
        public string? Location { get; set; }
    }
}
