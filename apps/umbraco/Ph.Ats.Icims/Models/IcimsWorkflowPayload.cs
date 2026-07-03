using System.Text.Json.Serialization;

namespace Ph.Ats.Icims.Models
{
    /// <summary>
    /// Outbound <c>POST /applicantworkflows</c> payload. Links a candidate person profile
    /// to a job requisition and records the initial submittal status + source tracking.
    /// </summary>
    public sealed class IcimsWorkflowPayload
    {
        /// <summary>
        /// iCIMS internal id of the job requisition.
        /// </summary>
        [JsonPropertyName("baseprofile")]
        public long BaseProfile { get; set; }

        /// <summary>
        /// iCIMS internal id of the candidate person profile.
        /// </summary>
        [JsonPropertyName("associatedprofile")]
        public long AssociatedProfile { get; set; }

        [JsonPropertyName("status")]
        public IcimsListNodeRef Status { get; set; } = new();

        [JsonPropertyName("sourcechannel")]
        public string SourceChannel { get; set; } = string.Empty;

        [JsonPropertyName("source")]
        public string Source { get; set; } = string.Empty;

        [JsonPropertyName("sourcename")]
        public string SourceName { get; set; } = string.Empty;
    }
}
