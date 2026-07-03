using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents the basic of a job application
    /// </summary>
    public class BasicApplication
    {
        [JsonProperty("id")]
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [JsonProperty("outcome")]
        [JsonPropertyName("outcome")]
        public string? Outcome { get; set; }

        [JsonProperty("stage")]
        [JsonPropertyName("stage")]
        public string? Stage { get; set; }

        [JsonProperty("job")]
        [JsonPropertyName("job")]
        public required BasicJob Job { get; set; }

        public override string ToString() => $"{Id}: {Outcome} {Stage} {Job}";
    }
}
