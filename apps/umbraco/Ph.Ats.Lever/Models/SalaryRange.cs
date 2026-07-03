using System.Text.Json.Serialization;

namespace Ph.Ats.Lever.Models
{
    /// <summary>
    /// Represents the Lever salary range
    /// Note that this is a new field that isn't in any feeds yet and so this is just a guess at the format based on the docs at https://github.com/lever/postings-api
    /// </summary>
    public class SalaryRange
    {
        [JsonPropertyName("currency")]
        public string? Currency { get; set; }

        [JsonPropertyName("interval")]
        public string? Interval { get; set; }

        [JsonPropertyName("min")]
        public double? Min { get; set; }

        [JsonPropertyName("max")]
        public double? Max { get; set; }

        public override string ToString() => $"{Currency} {Min}-{Max} {Interval}";
    }
}
