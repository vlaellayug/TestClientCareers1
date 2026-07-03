using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Ph.Recognitions.Models.Dashboard
{
    public class DashboardUpdateRecognitionRequest
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("message")]
        [MaxLength(4000)]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("visible")]
        public string Visible { get; set; } = string.Empty;

        [JsonPropertyName("approve")]
        public string Approve { get; set; } = string.Empty;
    }
}
