using System.Text.Json.Serialization;

namespace Ph.Ats.Icims.Models
{
    /// <summary>
    /// Lightweight candidate identity returned by <c>GET /people/by-email</c> and
    /// produced from the <c>Location</c> header on a successful <c>POST /people</c>.
    /// </summary>
    public sealed class IcimsCandidateRef
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("email")]
        public string? Email { get; set; }

        [JsonPropertyName("firstname")]
        public string? FirstName { get; set; }

        [JsonPropertyName("lastname")]
        public string? LastName { get; set; }
    }
}
