using System.Text.Json.Serialization;

namespace Ph.Ats.MockAts.Models
{
    /// <summary>
    /// Mock ATS screening question schema. Serialised as JSON into <see cref="FakeVacancy.QuestionsRaw"/>
    /// and consumed verbatim by the Mock EasyApply form builder. The shape mirrors the v2 generic
    /// form contract directly so the mock has no ATS-specific translation step.
    /// </summary>
    public sealed class MockScreeningQuestionSet
    {
        [JsonPropertyName("setKey")]
        public string SetKey { get; set; } = "screening";

        [JsonPropertyName("requiresCoverLetter")]
        public bool RequiresCoverLetter { get; set; }

        [JsonPropertyName("questions")]
        public List<MockScreeningQuestion> Questions { get; set; } = [];
    }

    public sealed class MockScreeningQuestion
    {
        /// <summary>Stable question identifier echoed back via questionMetadata on submission.</summary>
        [JsonPropertyName("key")]
        public string Key { get; set; } = string.Empty;

        /// <summary>Control type: text, textarea, singleSelect, multiSelect, checkbox.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = "text";

        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("placeholder")]
        public string? Placeholder { get; set; }

        [JsonPropertyName("helpText")]
        public string? HelpText { get; set; }

        [JsonPropertyName("descriptionHtml")]
        public string? DescriptionHtml { get; set; }

        [JsonPropertyName("required")]
        public bool Required { get; set; }

        [JsonPropertyName("defaultValue")]
        public object? DefaultValue { get; set; }

        [JsonPropertyName("maxLength")]
        public int? MaxLength { get; set; }

        [JsonPropertyName("validationMessage")]
        public string? ValidationMessage { get; set; }

        [JsonPropertyName("apiValidation")]
        public bool ApiValidation { get; set; }

        [JsonPropertyName("visibleWhenFieldId")]
        public string? VisibleWhenFieldId { get; set; }

        [JsonPropertyName("visibleWhenValue")]
        public string? VisibleWhenValue { get; set; }

        [JsonPropertyName("order")]
        public int Order { get; set; }

        [JsonPropertyName("options")]
        public List<MockScreeningOption> Options { get; set; } = [];
    }

    public sealed class MockScreeningOption
    {
        [JsonPropertyName("key")]
        public string Key { get; set; } = string.Empty;

        [JsonPropertyName("value")]
        public string Value { get; set; } = string.Empty;

        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;
    }
}
