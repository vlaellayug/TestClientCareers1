namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Represents a Workday job family (that is part of a <see cref="WorkdayJobFamilyGroup"/>).
    /// </summary>
    public sealed class WorkdayJobFamily
    {
        /// <summary>
        /// Gets the WID
        /// </summary>
        public required string Id { get; set; }

        /// <summary>
        /// Gets the readable Workday external ID for the family when available.
        /// </summary>
        public string? ExternalId { get; set; }

        /// <summary>
        /// Gets the job family name
        /// </summary>
        public required string Name { get; set; }

        /// <summary>
        /// Gets the optional summary of the job family
        /// </summary>
        public string? Summary { get; set; }

        /// <summary>
        /// Gets the stable key identifier for the field, which prefers the readable Workday family ID.
        /// </summary>
        public string KeyId => !string.IsNullOrEmpty(ExternalId) ? ExternalId : !string.IsNullOrEmpty(Name) ? Name : Id;

        /// <summary>
        /// Gets the job profile Ids in this group
        /// </summary>
        public Dictionary<string, string> JobProfiles { get; set; } = [];

        /// <summary>
        /// Gets the value we will use to describe this job family in the UI
        /// </summary>
        public string Description => !string.IsNullOrEmpty(this.Summary) ? this.Summary : this.Name;

        public override string ToString() => $"{this.Name} - '{this.Summary}' ({this.Id}) [{string.Join(", ", JobProfiles.Values)}]";
    }
}
