using System.Text.Json.Serialization;

namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Represents the status of a candidate's application for a job, including whether they have applied and the details of their application if available.
    /// </summary>
    public sealed class CandidateApplicationStatus
    {
        /// <summary>
        /// Gets whether the candidate has applied for the job.
        /// </summary>
        [JsonPropertyName("hasApplied")]
        public bool HasApplied { get; set; }

        /// <summary>
        /// Gets the application details if the candidate has applied for the job (null if they have not).
        /// </summary>
        [JsonPropertyName("application")]
        public JobAppliedTo? Application { get; set; }

        /// <summary>
        /// Gets a default instance of <see cref="CandidateApplicationStatus"/> indicating that the candidate has not applied for any job.
        /// </summary>
        public static CandidateApplicationStatus NotAppliedStatus => new()
        {
            HasApplied = false
        };
    }
}
