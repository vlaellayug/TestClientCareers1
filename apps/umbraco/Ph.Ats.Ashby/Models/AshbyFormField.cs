using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    public sealed class AshbyFormField
    {
        [JsonPropertyName("isRequired")]
        public bool IsRequired { get; set; }

        [JsonPropertyName("field")]
        public AshbyFieldDefinition? Field { get; set; }

        [JsonPropertyName("descriptionHtml")]
        public string? DescriptionHtml { get; set; }

        [JsonPropertyName("descriptionPlain")]
        public string? DescriptionPlain { get; set; }
    }
}
