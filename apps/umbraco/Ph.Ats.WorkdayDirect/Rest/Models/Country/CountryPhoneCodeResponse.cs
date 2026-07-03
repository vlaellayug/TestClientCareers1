using System.Text.Json.Serialization;

namespace Ph.Ats.WorkdayDirect.Rest.Models.Country
{
    // Represents the entire JSON response object
    public sealed class CountryPhoneCodeResponse
    {
        [JsonPropertyName("total")]
        public int Total { get; set; }

        [JsonPropertyName("data")]
        public List<CountryPhoneCodeData> Data { get; set; } = new();
    }

    // Represents each object inside the "data" array
    public sealed class CountryPhoneCodeData
    {
        [JsonPropertyName("id")]
        public required string Id { get; set; } // This is the WID you want

        [JsonPropertyName("country")]
        public CountryDetail? Country { get; set; }
    }

    // Represents the nested "country" object
    public sealed class CountryDetail
    {
        [JsonPropertyName("ISO_3166-1_Alpha-3_Code")]
        public string? Alpha3Code { get; set; } // This is your lookup key ("GBR")
    }
}
