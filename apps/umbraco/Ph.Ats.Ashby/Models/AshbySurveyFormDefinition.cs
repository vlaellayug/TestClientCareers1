using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    public sealed class AshbySurveyFormDefinition
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("isArchived")]
        public bool IsArchived { get; set; }

        [JsonPropertyName("formDefinition")]
        public AshbyApplicationFormDefinition? FormDefinition { get; set; }

        /// <summary>
        /// Ashby survey type, e.g. <c>Diversity</c>, <c>CandidateDataConsent</c>.
        /// </summary>
        [JsonPropertyName("surveyType")]
        public string? SurveyType { get; set; }

        public override string ToString() => $"{Id}: {Title} ({SurveyType})";
    }
}
