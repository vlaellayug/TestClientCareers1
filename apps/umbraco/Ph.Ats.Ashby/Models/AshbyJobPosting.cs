using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    /// <summary>
    /// Represents a single item from <c>jobPosting.list</c>.
    /// </summary>
    public sealed class AshbyJobPosting : AshbyJobBase
    {
        [JsonPropertyName("locationExternalName")]
        public string? LocationExternalName { get; set; }

        [JsonPropertyName("compensationTierSummary")]
        public string? CompensationTierSummary { get; set; }

        [JsonPropertyName("shouldDisplayCompensationOnJobBoard")]
        public bool DisplayCompensationOnJobBoard { get; set; }
    }
}
