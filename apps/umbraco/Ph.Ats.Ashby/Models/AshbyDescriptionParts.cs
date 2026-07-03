using System.Text.Json.Serialization;
using Ph.BasePackage.Helpers;

namespace Ph.Ats.Ashby.Models
{
    public sealed class AshbyDescriptionParts
    {
        [JsonPropertyName("descriptionOpening")]
        public AshbyHtmlPlain? DescriptionOpening { get; set; }

        [JsonPropertyName("descriptionBody")]
        public AshbyHtmlPlain? DescriptionBody { get; set; }

        [JsonPropertyName("descriptionClosing")]
        public AshbyHtmlPlain? DescriptionClosing { get; set; }

        public override string ToString() => SummaryHelper.GetFirstSentenceOrTruncate(DescriptionOpening?.ToString(), 50);
    }

    public sealed class AshbyHtmlPlain
    {
        [JsonPropertyName("html")]
        public string? Html { get; set; }

        [JsonPropertyName("plain")]
        public string? Plain { get; set; }

        public override string ToString() => Plain ?? "[NO CONTENT]";
    }
}
