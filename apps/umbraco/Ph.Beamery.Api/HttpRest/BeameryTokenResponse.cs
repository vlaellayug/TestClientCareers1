using System.Text.Json.Serialization;

namespace Ph.Beamery.Api.HttpRest
{
    public class BeameryTokenResponse
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;
    }
}
