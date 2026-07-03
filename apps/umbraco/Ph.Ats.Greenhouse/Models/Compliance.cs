using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    public class Compliance
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("questions")]
        public List<Question> Questions { get; set; } = [];

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        public override string ToString() => $"Type: {Type} ({string.Join(", ", Questions)})";
    }
}
