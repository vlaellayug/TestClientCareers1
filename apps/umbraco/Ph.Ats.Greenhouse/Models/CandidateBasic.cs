using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// A simplified representation of a candidate's basic information
    /// </summary>
    public class CandidateBasic
    {
        [JsonPropertyName("email")]
        public required string Email { get; set; }

        [JsonPropertyName("first_name")]
        public required string FirstName { get; set; }

        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [JsonPropertyName("last_name")]
        public required string LastName { get; set; }

        [JsonPropertyName("phone")]
        public string? Phone { get; set; }
    }
}
