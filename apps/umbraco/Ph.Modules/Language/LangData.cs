using System.Text.Json.Serialization;

namespace Ph.Modules.Language
{
    /// <summary>
    /// Used to transfer language data to client side.
    /// </summary>
    public sealed class LangData
    {
        [JsonPropertyName("countryCode")]
        public string? CountryCode { get; set; }

        [JsonPropertyName("cultureUrl")]
        public CultureUrl? CultureUrl { get; set; }

        [JsonPropertyName("messageText")]
        public string? MessageText { get; set; }

        [JsonPropertyName("buttonText")]
        public string? ButtonText { get; set; }
    }
}
