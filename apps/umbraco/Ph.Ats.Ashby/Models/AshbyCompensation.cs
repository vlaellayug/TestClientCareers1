using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    public sealed class AshbyCompensation
    {
        [JsonPropertyName("compensationTierSummary")]
        public string? CompensationTierSummary { get; set; }

        [JsonPropertyName("summaryComponents")]
        public IReadOnlyList<AshbyCompensationComponent>? SummaryComponents { get; set; }

        [JsonPropertyName("compensationTiers")]
        public IReadOnlyList<AshbyCompensationTier>? CompensationTiers { get; set; }

        [JsonPropertyName("shouldDisplayCompensation")]
        public bool ShouldDisplayCompensation { get; set; }

        public override string ToString() => this.CompensationTierSummary ?? "[NOT SET]";
    }

    public sealed class AshbyCompensationComponent
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("summary")]
        public string? Summary { get; set; }

        [JsonPropertyName("compensationType")]
        public string? CompensationType { get; set; }

        [JsonPropertyName("interval")]
        public string? Interval { get; set; }

        [JsonPropertyName("currencyCode")]
        public string? CurrencyCode { get; set; }

        [JsonPropertyName("minValue")]
        public decimal? MinValue { get; set; }

        [JsonPropertyName("maxValue")]
        public decimal? MaxValue { get; set; }

        public override string ToString() => $"{Summary} {CurrencyCode} {MinValue} - {MaxValue} {Interval}";
    }

    public sealed class AshbyCompensationTier
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("tierSummary")]
        public string? TierSummary { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("additionalInformation")]
        public string? AdditionalInformation { get; set; }

        [JsonPropertyName("components")]
        public IReadOnlyList<AshbyCompensationComponent>? Components { get; set; }
    }
}
