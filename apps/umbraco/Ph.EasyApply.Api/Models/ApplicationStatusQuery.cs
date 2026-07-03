using System.ComponentModel.DataAnnotations;

namespace Ph.EasyApply.Api.Models
{
    /// <summary>
    /// Query binding model for checking generic application status.
    /// </summary>
    public sealed class ApplicationStatusQuery
    {
        /// <summary>
        /// Gets the candidate identifier to check for an existing application.
        /// </summary>
        [Required]
        public string CandidateId { get; init; } = string.Empty;

        /// <summary>
        /// Gets the job identifier to check against the candidate.
        /// </summary>
        [Required]
        public string JobId { get; init; } = string.Empty;
    }
}
