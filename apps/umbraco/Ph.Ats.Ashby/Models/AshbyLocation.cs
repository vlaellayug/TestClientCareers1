using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    /// <summary>
    /// A single item from <c>location.list</c>.
    /// </summary>
    public sealed class AshbyLocation
    {
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("externalName")]
        public string? ExternalName { get; set; }

        [JsonPropertyName("isArchived")]
        public bool IsArchived { get; set; }

        [JsonPropertyName("address")]
        public AshbyAddress? Address { get; set; }

        [JsonPropertyName("isRemote")]
        public bool? IsRemote { get; set; }

        [JsonPropertyName("workplaceType")]
        public string? WorkplaceType { get; set; }

        [JsonPropertyName("parentLocationId")]
        public string? ParentLocationId { get; set; }

        /// <summary>
        /// Ashby distinguishes <c>Location</c> from <c>Region</c> when location hierarchy is included.
        /// </summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("extraData")]
        public JsonElement? ExtraData { get; set; }

        public override string ToString() => $"{Name ?? ExternalName} ({Id})";
    }
}
