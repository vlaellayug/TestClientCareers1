using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    public class AnswerOption
    {
        [JsonPropertyName("id")]
        public object? Id { get; set; }

        [JsonPropertyName("label")]
        public string? Label { get; set; }

        [JsonPropertyName("free_form")]
        public bool FreeForm { get; set; }

        [JsonPropertyName("decline_to_answer")]
        public bool DeclineToAnswer { get; set; }
    }
}
