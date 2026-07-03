using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents the basics of a candidate
    /// </summary>
    public class BasicCandidate
    {
        [JsonProperty("id")]
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [JsonProperty("firstName")]
        [JsonPropertyName("firstName")]
        public string? FirstName { get; set; }

        [JsonProperty("lastName")]
        [JsonPropertyName("lastName")]
        public string? LastName { get; set; }

        [JsonProperty("email")]
        [JsonPropertyName("email")]
        public string? Email { get; set; }

        public override string ToString() => $"{FirstName} {LastName} {Email}";
    }
}
