using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    public class Question
    {
        [JsonPropertyName("id")]
        public long? Id { get; set; }

        [JsonPropertyName("required")]
        public bool Required { get; set; }

        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("fields")]
        public List<Field> Fields { get; set; } = [];

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [MemberNotNullWhen(returnValue: true, nameof(Description))]
        public bool HasDescription => !string.IsNullOrEmpty(Description);

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("answer_options")]
        public List<AnswerOption>? AnswerOptions { get; set; }

        [MemberNotNullWhen(returnValue: true, nameof(AnswerOptions))]
        public bool HasAnswerOptions => AnswerOptions != null && AnswerOptions.Count > 0;

        public override string ToString() => $"Question {Label} ({Description})" + (Required ? " *" : string.Empty) + " (" + string.Join(", ", Fields) + ")";
    }
}
