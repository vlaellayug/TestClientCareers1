using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Represents the configuration
    /// </summary>
    public sealed class DashboardConfig
    {
        [JsonProperty("searchName")]
        [JsonPropertyName("searchName")]
        public string SearchName { get; set; } = string.Empty;

        [JsonProperty("atsName")]
        [JsonPropertyName("atsName")]
        public string AtsName { get; set; } = string.Empty;

        [JsonProperty("introMessage")]
        [JsonPropertyName("introMessage")]
        public string IntroMessage { get; set; } = string.Empty;

        [JsonProperty("properties")]
        [JsonPropertyName("properties")]
        public Dictionary<string, string> Properties { get; } = [];

        [JsonProperty("indexManagement")]
        [JsonPropertyName("indexManagement")]
        public bool IndexManagement { get; set; }

        [JsonProperty("cacheManagement")]
        [JsonPropertyName("cacheManagement")]
        public bool CacheManagement { get; set; } = true;

        [JsonProperty("indexName")]
        [JsonPropertyName("indexName")]
        public string IndexName { get; set; } = string.Empty;

        /// <summary>
        /// True when the configured ATS exposes a per-job change signal that lets the import pipeline skip
        /// detail fetches for unchanged jobs. The dashboard uses this to hide the &quot;Fast&quot; update mode for
        /// providers where partial updates aren&apos;t available.
        /// </summary>
        [JsonProperty("supportsSummarySkip")]
        [JsonPropertyName("supportsSummarySkip")]
        public bool SupportsSummarySkip { get; set; }
    }
}
