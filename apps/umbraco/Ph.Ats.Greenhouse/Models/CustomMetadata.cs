using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    public class CurrencyRange
    {
        [JsonPropertyName("unit")]
        public string? Unit { get; set; }

        [JsonPropertyName("max_value")]
        public string? MaxValue { get; set; }

        [JsonPropertyName("min_value")]
        public string? MinValue { get; set; }

        public override string ToString() => $"{MinValue} - {MaxValue} {Unit}";
    }
}
