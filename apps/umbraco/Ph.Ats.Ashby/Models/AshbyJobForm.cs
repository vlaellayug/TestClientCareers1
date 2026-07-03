using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    /// <summary>
    /// The basic job properties plus the application and survey form definitions returned by
    /// <c>jobPosting.info</c>. Used to drive the Easy Apply flow.
    /// </summary>
    public sealed class AshbyJobForm : AshbyJobBase
    {
        [JsonPropertyName("applicationFormDefinition")]
        public AshbyApplicationFormDefinition? ApplicationFormDefinition { get; set; }

        [JsonPropertyName("surveyFormDefinitions")]
        public List<AshbySurveyFormDefinition>? SurveyFormDefinitions { get; set; }
    }
}
