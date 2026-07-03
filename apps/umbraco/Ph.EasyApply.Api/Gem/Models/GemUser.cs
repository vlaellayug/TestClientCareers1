using System.Text.Json.Serialization;

namespace Ph.EasyApply.Api.Gem.Models
{
    /// <summary>
    /// Represents a GEM user returned from the API
    /// </summary>
    public sealed class GemUser
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        public override string ToString() => $"{Name} {Email} ({Id})";
    }
}
