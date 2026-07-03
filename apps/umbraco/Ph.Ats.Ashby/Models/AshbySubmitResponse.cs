using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    /// <summary>
    /// The <c>applicationForm.submit</c> response body's <c>results</c> object.
    /// </summary>
    public sealed class AshbySubmitResponse
    {
        [JsonPropertyName("submittedFormInstanceId")]
        public string? SubmittedFormInstanceId { get; set; }

        [JsonPropertyName("submittedFormInstance")]
        public AshbySubmittedFormInstance? SubmittedFormInstance { get; set; }

        [JsonIgnore]
        public string ResolvedSubmittedFormInstanceId => SubmittedFormInstanceId ?? SubmittedFormInstance?.Id ?? string.Empty;

        /// <summary>
        /// True when Ashby accepted the request shape but refused the application
        /// (e.g. duplicate, application limit). Surface <see cref="BlockMessageForCandidateHtml"/> when set.
        /// </summary>
        [JsonPropertyName("blocked")]
        public bool Blocked { get; set; }

        [JsonPropertyName("blockMessageForCandidateHtml")]
        public string? BlockMessageForCandidateHtml { get; set; }
    }

    public sealed class AshbySubmittedFormInstance
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
    }
}
