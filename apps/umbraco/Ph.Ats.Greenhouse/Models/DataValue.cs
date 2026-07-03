using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    public class DataValue
    {
        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("value")]
        public object? Value { get; set; }

        public override string ToString() => $"{Label}: {Value}";
    }
}
