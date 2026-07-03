using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents a candidate and their applications
    /// </summary>
    public sealed class CandidateApplications
    {
        [JsonProperty("candidate")]
        [JsonPropertyName("candidate")]
        public required BasicCandidate Candidate { get; set; }

        [JsonProperty("applications")]
        [JsonPropertyName("applications")]
        public IEnumerable<BasicApplication>? Applications { get; set; }

        public override string ToString() => $"{this.Candidate}";
    }
}
