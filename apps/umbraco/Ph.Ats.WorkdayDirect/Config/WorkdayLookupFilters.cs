namespace Ph.Ats.WorkdayDirect.Config
{
    /// <summary>
    /// Defines optional exclusions for Workday lookup values keyed by Workday reference type.
    /// </summary>
    public sealed class WorkdayLookupFilters
    {
        /// <summary>
        /// Gets or sets exclusion rules keyed by Workday reference type, for example <c>Phone_Device_Type_ID</c>.
        /// </summary>
        public Dictionary<string, WorkdayLookupExclusionRule> ExclusionsByReferenceType { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Defines the exact ids and labels to remove from a single Workday reference list,
    /// and an optional allowlist of ids that restricts results to only those entries.
    /// </summary>
    public sealed class WorkdayLookupExclusionRule
    {
        /// <summary>
        /// Gets or sets the exact lookup ids to exclude.
        /// </summary>
        public string[] ExcludedIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the exact lookup labels to exclude.
        /// </summary>
        public string[] ExcludedLabels { get; set; } = [];

        /// <summary>
        /// Gets or sets an optional allowlist of lookup ids. When non-empty, only items whose id
        /// appears in this list are returned. Applied after <see cref="ExcludedIds"/> and <see cref="ExcludedLabels"/>.
        /// </summary>
        public string[] AllowedIds { get; set; } = [];
    }
}
