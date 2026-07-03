using System.Text.Json.Serialization;

namespace Ph.Dashboards.Models
{
    public sealed class GraderQuery
    {
        [JsonPropertyName("ids")]
        public string[] Ids { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Get or set whether to lint the job content
        /// </summary>
        [JsonPropertyName("lint")]
        public bool Lint { get; set; }

        /// <summary>
        /// Get or set whether to perform sentiment analysis
        /// </summary>
        [JsonPropertyName("sentiment")]
        public bool Sentiment { get; set; }

        /// <summary>
        /// Get or set whether to perform readabity analysis
        /// </summary>
        [JsonPropertyName("readability")]
        public bool Readability { get; set; }

        /// <summary>
        /// Get or set whether to perform gender bias analysis
        /// </summary>
        [JsonPropertyName("genderBias")]
        public bool GenderBias { get; set; }

        /// <summary>
        /// Get or set the culture
        /// </summary>
        [JsonPropertyName("culture")]
        public string? Culture { get; set; }
    }
}
