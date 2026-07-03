using System.Text.Json.Serialization;

namespace Ph.Ats.Icims.Models
{
    /// <summary>
    /// The full address payload returned by
    /// <c>GET {Base_URL}/companies/{companyId}/fields/addresses/{id}</c>.
    /// </summary>
    public sealed class IcimsAddress
    {
        [JsonPropertyName("addressstreet1")]
        public string? AddressStreet1 { get; set; }

        [JsonPropertyName("addressstreet2")]
        public string? AddressStreet2 { get; set; }

        [JsonPropertyName("addresscity")]
        public string? AddressCity { get; set; }

        [JsonPropertyName("addresszip")]
        public string? AddressZip { get; set; }

        [JsonPropertyName("addressstate")]
        public IcimsAddressLocale? AddressState { get; set; }

        [JsonPropertyName("addresscountry")]
        public IcimsAddressLocale? AddressCountry { get; set; }
    }

    /// <summary>
    /// State/country reference returned inside an <see cref="IcimsAddress"/>.
    /// </summary>
    public sealed class IcimsAddressLocale
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("abbrev")]
        public string? Abbrev { get; set; }

        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }
}
