using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    /// <summary>
    /// The minimal subset of the <c>application.info</c> response we need to fan out survey submissions.
    /// </summary>
    public sealed class AshbyApplicationInfo
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("candidateId")]
        public string CandidateId { get; set; } = string.Empty;

        [JsonPropertyName("candidate")]
        public AshbyApplicationCandidateInfo? Candidate { get; set; }

        [JsonIgnore]
        public string ResolvedCandidateId => string.IsNullOrWhiteSpace(CandidateId)
            ? Candidate?.Id ?? string.Empty
            : CandidateId;
    }

    public sealed class AshbyApplicationCandidateInfo
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
    }
}
