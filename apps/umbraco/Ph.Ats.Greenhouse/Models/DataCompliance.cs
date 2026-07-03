using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    public class DataCompliance
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("requires_consent")]
        public bool RequiresConsent { get; set; }

        [JsonPropertyName("requires_processing_consent")]
        public bool RequiresProcessingConsent { get; set; }

        [JsonPropertyName("requires_retention_consent")]
        public bool RequiresRetentionConsent { get; set; }

        [JsonPropertyName("retention_period")]
        public object? RetentionPeriod { get; set; }

        public override string ToString() => $"Type:{Type}, Consent: {RequiresConsent}, Processing: {RequiresProcessingConsent}, Retention: {RequiresRetentionConsent}, Period: {RetentionPeriod}";
    }
}
