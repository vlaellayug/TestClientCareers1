using System.Text.Json.Serialization;

namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// A question within a questionnaire
    /// </summary>
    public sealed class Question
    {
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [JsonPropertyName("type")]
        public required string Type { get; set; }

        [JsonPropertyName("name")]
        public required string Name { get; set; }

        [JsonPropertyName("order")]
        public required string Order { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("required")]
        public required bool Required { get; set; }

        [JsonPropertyName("answers")]
        public List<Answer> Answers { get; set; } = [];

        // Is this question shown conditionally?
        [JsonPropertyName("isBranching")]
        public bool IsBranching { get; set; }

        // Parent question (the one whose answer controls this question)
        [JsonPropertyName("parentQuestionId")]
        public string? ParentQuestionId { get; set; }

        // Which answers on the parent question trigger this question
        [JsonPropertyName("branchAnswerIds")]
        public List<string> BranchAnswerIds { get; set; } = [];

        public override string ToString() => $"{Name} ({Type})";
    }

    /// <summary>
    /// A possible answer to a question in a questionnaire
    /// </summary>
    public sealed class Answer
    {
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [JsonPropertyName("name")]
        public required string Name { get; set; }

        public override string ToString() => $"{Name} ({Id})";
    }

    /// <summary>
    /// Represents a questionnaire containing multiple questions.
    /// </summary>
    public sealed class Questionnaire
    {
        [JsonPropertyName("questionnaireId")]
        public required string QuestionnaireId { get; set; }

        [JsonPropertyName("reference")]
        public required string Reference { get; set; }

        [JsonPropertyName("name")]
        public required string Name { get; set; }

        [JsonPropertyName("instructions")]
        public string? Instructions { get; set; }

        [JsonPropertyName("questions")]
        public List<Question> Questions { get; set; } = [];

        public override string ToString() => $"{Name} ({QuestionnaireId})";
    }
}
