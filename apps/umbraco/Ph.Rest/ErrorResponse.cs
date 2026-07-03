using System.Text.Json.Serialization;

namespace Ph.Rest
{
    /// <summary>
    /// Represents an Error response from the API. Change to match API.
    /// </summary>
    public class ErrorResponse : IErrorResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("status")]
        public int StatusCode { get; set; }

        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        public override string ToString()
        {
            return $"Status: {StatusCode}, Code: {Code}, ID: {Id}, Message: {Message}";
        }
    }
}
