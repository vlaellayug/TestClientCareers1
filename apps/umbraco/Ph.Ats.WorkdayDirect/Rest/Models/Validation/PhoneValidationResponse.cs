using System.Text.Json.Serialization;

namespace Ph.Ats.WorkdayDirect.Rest.Models.Validation
{
    public sealed class ErrorMessage
    {
        [JsonPropertyName("error")]
        public string? Error { get; set; }

        [JsonPropertyName("code")]
        public string? Code { get; set; }

        public override string ToString()
        {
            return $"{Code}: {Error}";
        }
    }

    public sealed class PhoneValidationResponse
    {
        [JsonPropertyName("error")]
        public string? Error { get; set; }

        [JsonPropertyName("errors")]
        public List<ErrorMessage> Errors { get; set; } = [];
    }
}
