namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Represents a job posting in Workday.
    /// </summary>
    /// <remarks>
    /// A single Workday job might have multiple postings, though we normally only get external postings.
    /// </remarks>
    public sealed class WorkdayPosting
    {
        public required string Reference { get; set; }

        public required string Id { get; set; }

        public required string Name { get; set; }

        public required string Title { get; set; }

        public string? Description { get; set; }

        public required WorkdayField JobPostingSiteReference { get; set; }

        public string? ExternalUrl { get; set; }

        public string? ExternalApplyUrl { get; set; }

        public DateTime? PostingStartDate { get; set; }

        public bool PrimaryPosting { get; set; }

        public bool ForecastedPayout { get; set; }

        public WorkdayField? JobFamilyReference { get; set; }

        public WorkdayField? JobFamilyGroupReference { get; set; }

        public WorkdayField? TimeTypeReference { get; set; }

        public WorkdayField? JobTypeReference { get; set; }

        public WorkdayField? SupervisoryOrgReference { get; set; }

        public WorkdayField? PrimaryLocation { get; set; }

        public List<WorkdayField> AdditionalLocations { get; set; } = [];

        public override string ToString() => $"{Reference}: {Title} [{PostingStartDate} {JobPostingSiteReference.Value}]";
    }
}
