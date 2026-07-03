using System.Text.Json.Serialization;

namespace Ph.Ats.SuccessFactors.Models
{
    /// <summary>
    /// Raw SuccessFactors payload persisted into the generic application source data for downstream form building.
    /// </summary>
    public sealed class SuccessFactorsApplicationSourcePayload
    {
        [JsonPropertyName("job")]
        public JobRequisition Job { get; set; } = null!;

        [JsonPropertyName("screeningQuestions")]
        public List<ScreeningQuestion> ScreeningQuestions { get; set; } = [];
    }
}
