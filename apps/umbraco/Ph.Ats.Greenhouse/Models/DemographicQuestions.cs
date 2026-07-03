using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    public class DemographicQuestions
    {
        [JsonPropertyName("header")]
        public string? Header { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("questions")]
        public List<Question> Questions { get; set; } = [];
    }
}
