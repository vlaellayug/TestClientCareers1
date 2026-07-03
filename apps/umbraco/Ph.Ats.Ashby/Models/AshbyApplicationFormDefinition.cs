using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    public sealed class AshbyApplicationFormDefinition
    {
        [JsonPropertyName("sections")]
        public IReadOnlyList<AshbyFormSection>? Sections { get; set; }

        public override string ToString() => string.Join(", ", this.Sections ?? []);
    }

    public sealed class AshbyFormSection
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("descriptionHtml")]
        public string? DescriptionHtml { get; set; }

        [JsonPropertyName("descriptionPlain")]
        public string? DescriptionPlain { get; set; }

        [JsonPropertyName("fields")]
        public IReadOnlyList<AshbyFormField>? Fields { get; set; }

        public override string ToString() => $"{Title}: ({Fields?.Count})";
    }
}
