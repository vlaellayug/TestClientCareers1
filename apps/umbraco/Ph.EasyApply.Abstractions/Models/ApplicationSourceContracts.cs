using System.Text.Json.Serialization;
using Ph.BasePackage.Configuration;

namespace Ph.EasyApply.Abstractions.Models
{
    /// <summary>
    /// Represents a request for the application form seed data.
    /// </summary>
    public sealed record ApplicationFormSourceRequest
    {
        [JsonPropertyName("jobId")]
        public string JobId { get; init; } = string.Empty;

        [JsonPropertyName("languageCode")]
        public string? LanguageCode { get; init; }
    }

    /// <summary>
    /// Represents the provider-agnostic seed data used to build an application form.
    /// </summary>
    public sealed record ApplicationFormSourceData
    {
        [JsonPropertyName("provider")]
        public ApplicationFormProvider Provider { get; init; } = ApplicationFormProvider.None;

        [JsonPropertyName("sourceKind")]
        public string SourceKind { get; init; } = string.Empty;

        [JsonPropertyName("languageCode")]
        public string? LanguageCode { get; init; }

        [JsonPropertyName("jobId")]
        public string JobId { get; init; } = string.Empty;

        [JsonPropertyName("originalId")]
        public string OriginalId { get; init; } = string.Empty;

        [JsonPropertyName("reference")]
        public string Reference { get; init; } = string.Empty;

        [JsonPropertyName("title")]
        public string Title { get; init; } = string.Empty;

        [JsonPropertyName("locationDisplay")]
        public string? LocationDisplay { get; init; }

        [JsonPropertyName("locations")]
        public IReadOnlyList<ApplicationFormSourceLocationData> Locations { get; init; } = [];

        [JsonPropertyName("rawQuestionnairePayload")]
        public string? RawQuestionnairePayload { get; init; }

        [JsonPropertyName("payloadFormat")]
        public string? PayloadFormat { get; init; }

        [JsonPropertyName("jobAttributes")]
        public IReadOnlyDictionary<string, string?> JobAttributes { get; init; } = new Dictionary<string, string?>();
    }

    /// <summary>
    /// Represents the minimal job location data required by the generic form pipeline.
    /// </summary>
    public sealed record ApplicationFormSourceLocationData
    {
        [JsonPropertyName("identifier")]
        public string Identifier { get; init; } = string.Empty;

        [JsonPropertyName("city")]
        public string? City { get; init; }

        [JsonPropertyName("region")]
        public string? Region { get; init; }

        [JsonPropertyName("country")]
        public string? Country { get; init; }

        [JsonPropertyName("countryCode")]
        public string? CountryCode { get; init; }

        [JsonPropertyName("postalCode")]
        public string? PostalCode { get; init; }
    }
}
