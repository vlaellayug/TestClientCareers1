using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// Represents a model that stores office data
    /// </summary>
    public class Office
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("location")]
        public string Location { get; set; } = string.Empty;

        [JsonPropertyName("parent_id")]
        public long? ParentId { get; set; }

        [JsonPropertyName("child_ids")]
        public IEnumerable<long> ChildIds { get; set; } = [];

        public override string ToString() => $"{Name} | {Location} ({Id})";
    }
}