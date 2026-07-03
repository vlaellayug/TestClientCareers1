using System.Text.Json.Serialization;

namespace Ph.Beamery.Api.Models.Json
{
    public class ContactResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
    }
}
