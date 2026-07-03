using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    public class Field
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("values")]
        public List<DataValue> Values { get; set; } = [];

        public string HtmlId => $"form-{Name}";

        public override string ToString() => $"{Name} [{Type}]: {string.Join(", ", Values)}";
    }
}
