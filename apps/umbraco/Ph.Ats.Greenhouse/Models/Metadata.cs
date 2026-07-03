using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// Represents a model that stores metadata
    /// </summary>
    public class Metadata
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("value")]
        public object? Value { get; set; }

        [JsonPropertyName("value_type")]
        public string ValueType { get; set; } = string.Empty;

        public T? GetConvertedValue<T>()
        {
            if (Value == null)
            {
                return default;
            }

            string? json = Value?.ToString();

            if (string.IsNullOrWhiteSpace(json))
            {
                return default;
            }

            try
            {
                return JsonSerializer.Deserialize<T>(json);
            }
            catch
            {
                return default;
            }
        }

        public override string ToString() => $"{Name}: {Value}";
    }

    public class Meta
    {
        [JsonPropertyName("total")]
        public long Total { get; set; }
    }
}
