using Ph.Ats.SmartRecruiters.Models.Json.JobsApi;

namespace Ph.Ats.SmartRecruiters.Models
{
    /// <summary>
    /// Represents a group of job details, grouped by reference
    /// </summary>
    public sealed class JobDetailGrouped : IJobGrouping
    {
        /// <summary>
        /// Gets the reference
        /// </summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>
        /// Gets the job details
        /// </summary>
        public IEnumerable<JobDetail> Jobs { get; set; } = [];
    }
}
