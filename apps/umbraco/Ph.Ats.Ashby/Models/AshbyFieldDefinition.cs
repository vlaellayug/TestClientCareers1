using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    /// <summary>
    /// One field on an Ashby application or survey form.
    /// </summary>
    public sealed class AshbyFieldDefinition
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Ashby field type, e.g. <c>String</c>, <c>Email</c>, <c>Phone</c>, <c>File</c>, <c>Location</c>,
        /// <c>ValueSelect</c>, <c>MultiValueSelect</c>, <c>Boolean</c>, <c>Number</c>, <c>Date</c>, <c>LongText</c>.
        /// </summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("path")]
        public string? Path { get; set; }

        [JsonPropertyName("humanReadablePath")]
        public string? HumanReadablePath { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("isNullable")]
        public bool IsNullable { get; set; }

        [JsonPropertyName("selectableValues")]
        public IReadOnlyList<AshbySelectableValue>? SelectableValues { get; set; }
    }

    public sealed class AshbySelectableValue
    {
        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("value")]
        public string Value { get; set; } = string.Empty;
    }
}
