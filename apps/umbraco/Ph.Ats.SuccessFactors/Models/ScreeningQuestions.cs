using System.Text.Json.Serialization;

namespace Ph.Ats.SuccessFactors.Models
{
    /// <summary>
    /// Screening question response for a single job entity
    /// </summary>
    public sealed class JobScreeningResponse
    {
        [JsonPropertyName("d")]
        public JobScreeningRequisition Data { get; set; } = new();
    }

    /// <summary>
    /// The req and associated questions
    /// </summary>
    /// <remarks>
    /// This represents the "d" object in the JSON
    /// </remarks>
    public sealed class JobScreeningRequisition
    {
        [JsonPropertyName("jobReqId")]
        public string JobReqId { get; set; } = string.Empty;

        [JsonPropertyName("jobReqScreeningQuestions")]
        public SapListWrapper<ScreeningQuestion> Questions { get; set; } = new();

        public override string ToString() => $"{this.JobReqId}: {this.Questions.Results?.Count ?? 0} questions";
    }

    /// <summary>
    /// The main question, possibly localised
    /// </summary>
    public sealed class ScreeningQuestion
    {
        [JsonPropertyName("questionId")]
        public required string QuestionId { get; set; }

        [JsonPropertyName("order")]
        public string? Order { get; set; }

        [JsonPropertyName("questionName")]
        public required string QuestionName { get; set; }

        [JsonPropertyName("questionDescription")]
        public string? QuestionDescription { get; set; }

        [JsonPropertyName("questionType")]
        public string? QuestionType { get; set; } // e.g., "QUESTION_MULTI_CHOICE"

        [JsonPropertyName("required")]
        public bool Required { get; set; }

        [JsonPropertyName("disqualifier")]
        public bool Disqualifier { get; set; }

        [JsonPropertyName("questionWeight")]
        public string? QuestionWeight { get; set; }

        [JsonPropertyName("locale")]
        public string? Locale { get; set; }

        [JsonPropertyName("questionParentId")]
        public string? QuestionParentId { get; set; }

        [JsonPropertyName("maxLength")]
        public string? MaxLength { get; set; }

        /// <summary>
        /// The list of choices
        /// </summary>
        [JsonPropertyName("choices")]
        public SapListWrapper<ScreeningChoice>? Choices { get; set; }

        public override string ToString() => $"{Order}. {QuestionName} [{QuestionType}]";
    }

    /// <summary>
    /// The possible choice(s) for a question
    /// </summary>
    public sealed class ScreeningChoice
    {
        [JsonPropertyName("optionId")]
        public required string OptionId { get; set; }

        [JsonPropertyName("optionValue")]
        public string? OptionValue { get; set; }

        [JsonPropertyName("optionLabel")]
        public string? OptionLabel { get; set; }

        [JsonPropertyName("locale")]
        public string? Locale { get; set; }

        public override string ToString() => OptionLabel ?? OptionValue ?? OptionId;
    }
}
