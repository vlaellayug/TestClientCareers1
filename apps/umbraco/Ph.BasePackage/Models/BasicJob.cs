using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents the very basic properties of a job
    /// </summary>
    public class BasicJob
    {
        [JsonProperty("id")]
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [JsonProperty("title")]
        [JsonPropertyName("title")]
        public required string Title { get; set; }

        public override string ToString() => $"{this.Id}: {Title}";
    }
}
