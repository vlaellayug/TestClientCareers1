using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    public sealed class AshbyLocationIds
    {
        [JsonPropertyName("primaryLocationId")]
        public string? PrimaryLocationId { get; set; }

        [JsonPropertyName("secondaryLocationIds")]
        public IReadOnlyList<string>? SecondaryLocationIds { get; set; }

        public override string ToString() => $"{PrimaryLocationId} + {string.Join(",", SecondaryLocationIds ?? [])}";
    }
}
