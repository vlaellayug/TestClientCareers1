using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ph.EasyApply.Api.Gem.Models
{
    /// <summary>
    /// Represents an error response from the GEM API.
    /// </summary>
    public sealed class GemErrorModel
    {
        /// <summary>
        /// The error status code
        /// </summary>
        [JsonPropertyName("code")]
        public int Code { get; set; }

        /// <summary>
        /// The error message JSON
        /// </summary>
        [JsonPropertyName("errors")]
        public JsonElement Errors { get; set; }

        /// <summary>
        /// The error status name
        /// </summary>
        [JsonPropertyName("status")]
        public string? Status { get; set; }

        public override string ToString() => $"({Code}) {Status}: {Errors}";
    }
}
