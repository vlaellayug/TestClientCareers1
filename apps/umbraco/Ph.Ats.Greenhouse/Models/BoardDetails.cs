using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// Represents the details of a job board
    /// </summary>
    public class BoardDetails
    {
        [JsonPropertyName("name")]
        public required string Name { get; set; }

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }
}
