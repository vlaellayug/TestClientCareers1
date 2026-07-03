using Ph.Ats.SmartRecruiters.Models.Json.Posting;

namespace Ph.Ats.SmartRecruiters.Models
{
    /// <summary>
    /// Represents a group of postings, grouped by reference
    /// </summary>
    public sealed class PostingDetailGrouped : IJobGrouping
    {
        /// <summary>
        /// Gets the reference
        /// </summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>
        /// Gets the postings
        /// </summary>
        public IEnumerable<PostingDetail> Postings { get; set; } = [];
    }
}
