using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Vacancy model used in the dashboard
    /// </summary>
    public sealed class DashboardVacancy
    {
        /// <summary>
        /// The internal job ID as used by Azure or GTS
        /// </summary>
        [JsonProperty("id")]
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        /// <summary>
        /// The original ATS ID; not modified for case
        /// </summary>
        [JsonProperty("atsId")]
        [JsonPropertyName("atsId")]
        public required string AtsId { get; set; }

        /// <summary>
        /// The original job reference
        /// </summary>
        [JsonProperty("reference")]
        [JsonPropertyName("reference")]
        public string Reference { get; set; } = string.Empty;

        /// <summary>
        /// The job title
        /// </summary>
        [JsonProperty("title")]
        [JsonPropertyName("title")]
        public required string Title { get; set; }

        /// <summary>
        /// The primary job URL
        /// </summary>
        [JsonProperty("url")]
        [JsonPropertyName("url")]
        public string Url { get; set; } = "#";

        /// <summary>
        /// The job team or category
        /// </summary>
        [JsonProperty("team")]
        [JsonPropertyName("team")]
        public string Team { get; set; } = string.Empty;

        /// <summary>
        /// The job location string
        /// </summary>
        [JsonProperty("location")]
        [JsonPropertyName("location")]
        public string Location { get; set; } = string.Empty;

        /// <summary>
        /// The date the job was posted
        /// </summary>
        [JsonProperty("displayDate")]
        [JsonPropertyName("displayDate")]
        public DateTime? DisplayDate { get; set; }

        /// <summary>
        /// The date the job was last updated
        /// </summary>
        [JsonProperty("updateDate")]
        [JsonPropertyName("updateDate")]
        public DateTime? UpdateDate { get; set; }
    }
}
