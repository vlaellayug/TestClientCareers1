using System.Text.Json.Serialization;

namespace Ph.Dashboards.Models
{
    /// <summary>
    /// A request item to content grader
    /// </summary>
    public sealed class GraderRequestItem
    {
        /// <summary>
        /// Get or set the job ID
        /// </summary>

        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Get or set the job URL
        /// </summary>

        [JsonPropertyName("uri")]
        public string Uri { get; set; } = string.Empty;

        /// <summary>
        /// Get or set the job title
        /// </summary>

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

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
        /// Gets whether or not to extract keywords
        /// </summary>

        [JsonPropertyName("keywords")]
        public bool Keywords { get; set; }

        /// <summary>
        /// Gets whether or not to check for transition words
        /// </summary>

        [JsonPropertyName("transitionWords")]
        public bool TransitionWords { get; set; }

        /// <summary>
        /// The grader mode. By default is job grader but can be set to "content" to grade none-job content.
        /// </summary>

        [JsonPropertyName("mode")]
        public string Mode { get; set; } = string.Empty;

        /// <summary>
        /// Get or set the content to analyse
        /// </summary>
        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }
}
