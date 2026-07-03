using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models.Answers
{
    public class AnswerOption
    {
        [JsonPropertyName("answer_option_id")]
        public long? AnswerOptionId { get; set; }

        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }

    public class DemographicAnswer
    {
        [JsonPropertyName("question_id")]
        public long QuestionId { get; set; }

        [JsonPropertyName("answer_options")]
        public List<AnswerOption> AnswerOptions { get; set; } = [];
    }

    public class AnswerResponses
    {
        [JsonPropertyName("demographic_answers")]
        public List<DemographicAnswer> DemographicAnswers { get; set; } = [];
    }
}
