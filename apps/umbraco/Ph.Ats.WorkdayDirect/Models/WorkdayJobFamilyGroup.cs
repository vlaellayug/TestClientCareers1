namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Represents a Workday job family group which contains many job families
    /// </summary>
    public sealed class WorkdayJobFamilyGroup
    {
        /// <summary>
        /// Gets the group WID
        /// </summary>
        public required string GroupId { get; set; }

        /// <summary>
        /// Gets the readable Workday external ID for the group when available.
        /// </summary>
        public string? GroupExternalId { get; set; }

        /// <summary>
        /// Gets the group name
        /// </summary>
        public required string GroupName { get; set; }

        /// <summary>
        /// Gets the optional summary of the group
        /// </summary>
        public required string? GroupSummary { get; set; }

        /// <summary>
        /// Gets the stable key identifier for the field, which prefers the readable Workday group ID.
        /// </summary>
        public string KeyId => !string.IsNullOrEmpty(GroupExternalId) ? GroupExternalId : !string.IsNullOrEmpty(GroupName) ? GroupName : GroupId;

        /// <summary>
        /// Gets the job families in this group
        /// </summary>
        public List<WorkdayJobFamily> JobFamilies { get; set; } = [];

        /// <summary>
        /// Gets the value we will use to describe this job family group in the UI
        /// </summary>
        public string Description => !string.IsNullOrEmpty(this.GroupSummary) ? this.GroupSummary : this.GroupName;

        public override string ToString() => $"{this.GroupName} - '{this.GroupSummary}' ({this.GroupId}) [{JobFamilies.Count}]";
    }
}
