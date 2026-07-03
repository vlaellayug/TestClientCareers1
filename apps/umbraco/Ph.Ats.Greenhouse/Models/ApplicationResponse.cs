using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    public class ApplicationResponse
    {
        [JsonPropertyName("success")]
        public string? Success { get; set; }

        [JsonPropertyName("status")]
        public int? StatusCode { get; set; }

        [JsonPropertyName("error")]
        public string? Error { get; set; }

        public override string ToString()
        {
            return $"Success: {Success}, StatusCode: {StatusCode}, Error: {Error}";
        }
    }
}
