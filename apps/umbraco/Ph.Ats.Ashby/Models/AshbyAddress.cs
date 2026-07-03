using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    public sealed class AshbyAddress
    {
        [JsonPropertyName("postalAddress")]
        public AshbyPostalAddress? PostalAddress { get; set; }

        public override string ToString() => this.PostalAddress?.ToString() ?? "[NOT SET]";
    }

    public sealed class AshbyPostalAddress
    {
        [JsonPropertyName("addressRegion")]
        public string? AddressRegion { get; set; }

        [JsonPropertyName("addressCountry")]
        public string? AddressCountry { get; set; }

        [JsonPropertyName("addressLocality")]
        public string? AddressLocality { get; set; }

        public override string ToString() => $"{AddressCountry}, {AddressRegion}, {AddressLocality}";
    }
}
