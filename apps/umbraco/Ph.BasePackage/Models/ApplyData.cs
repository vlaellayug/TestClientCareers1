using System.Text.Json.Serialization;
using Ph.BasePackage.Core;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Used to temporarily hold data within the application process
    /// </summary>occurred
    public class ApplyData : IApplyData
    {
        /// <summary>
        /// Gets the unique application identifier
        /// </summary>
        [JsonPropertyName("applicationId")]
        public required string ApplicationId { get; set; }

        /// <summary>
        /// Gets the job ID
        /// </summary>
        [JsonPropertyName("jobId")]
        public string JobId { get; set; } = string.Empty;

        /// <summary>
        /// Gets the job reference
        /// </summary>
        [JsonPropertyName("reference")]
        public string JobReference { get; set; } = string.Empty;

        /// <summary>
        /// Gets the job title
        /// </summary>
        [JsonPropertyName("jobTitle")]
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>
        /// Gets the candidate's first name
        /// </summary>
        [JsonPropertyName("firstName")]
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets the candidate's last name
        /// </summary>
        [JsonPropertyName("lastName")]
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets whether the application was successful
        /// </summary>
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        /// <summary>
        /// Gets any message
        /// </summary>
        [JsonPropertyName("message")]
        public string? Message { get; set; }

        /// <summary>
        /// Gets the outcome
        /// </summary>
        [JsonPropertyName("outcome")]
        public string? Oucome { get; set; }

        /// <summary>
        /// Gets any rejection reason for the application
        /// </summary>
        [JsonPropertyName("rejectionReason")]
        public string? RejectionReason { get; set; }

        /// <summary>
        /// Gets the unique identifier for the candidate in the system
        /// </summary>
        [JsonPropertyName("candidateId")]
        public string? CandidateId { get; set; }

        /// <summary>
        /// Gets the language code for the application, if applicable (e.g. for multilingual applications)
        /// </summary>
        [JsonPropertyName("languageCode")]
        public string? LanguageCode { get; set; }

        /// <summary>
        /// Gets any optional additional data
        /// </summary>
        [JsonPropertyName("additionalData")]
        public Dictionary<string, string>? AdditionalData { get; set; } = [];
    }
}
