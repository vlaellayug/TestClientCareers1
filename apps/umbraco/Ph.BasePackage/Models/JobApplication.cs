using System.Text.Json.Serialization;
using Newtonsoft.Json;
using Ph.BasePackage.Models;

namespace Ph.BasePackage.Models
{

    /// <summary>
    /// Represents the basics of a job application
    /// </summary>
    public class JobApplication
    {
        [JsonProperty("id")]
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [JsonProperty("updatedDate")]
        [JsonPropertyName("updatedDate")]
        public DateTime? UpdatedDate { get; set; }

        [JsonProperty("changedDate")]
        [JsonPropertyName("changedDate")]
        public DateTime ChangedDate { get; set; }

        [JsonProperty("createDate")]
        [JsonPropertyName("createDate")]
        public DateTime? CreateDate { get; set; }

        [JsonProperty("job")]
        [JsonPropertyName("job")]
        public required BasicJob Job { get; set; }

        [JsonProperty("candidate")]
        [JsonPropertyName("candidate")]
        public required BasicCandidate Candidate { get; set; }
    }
}
