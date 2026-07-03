using System.Text.Json.Serialization;

namespace Ph.Ats.WorkdayDirect.Rest.Models.Validation
{
    // Used for phone number validation REST API calls

    public sealed class CountryPhoneCode
    {
        [JsonPropertyName("id")]
        public required string Id { get; set; }
    }

    public sealed class DeviceType
    {
        [JsonPropertyName("id")]
        public required string Id { get; set; }
    }

    public sealed class PhoneValidationRequest
    {
        [JsonPropertyName("deviceType")]
        public required DeviceType DeviceType { get; set; }

        [JsonPropertyName("completePhoneNumber")]
        public required string CompletePhoneNumber { get; set; }

        [JsonPropertyName("countryPhoneCode")]
        public required CountryPhoneCode CountryPhoneCode { get; set; }
    }
}
