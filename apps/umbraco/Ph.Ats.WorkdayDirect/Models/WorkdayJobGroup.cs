using Ph.BasePackage.Core;

namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Represents a single job entity grouped by available language variations.
    /// </summary>
    public sealed class WorkdayJobGroup : INewContent
    {
        /// <summary>
        /// Gets the Workday ID (WID).
        /// </summary>
        public required string Id { get; set; }

        /// <summary>
        /// Gets the job reference (e.g., R-001115). We use this as the main <see cref="Identifier"/>
        /// </summary>
        public required string Reference { get; set; }

        /// <summary>
        /// Gets the job title (derived from the Default Language, or the first available language).
        /// </summary>
        public required string Title { get; set; }

        /// <summary>
        /// Gets the job data keyed by language code (e.g., "en_US", "es").
        /// </summary>
        public Dictionary<string, WorkdayJob> Jobs { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// We use the reference for this
        /// </summary>
        public string Identifier => this.Reference;

        public bool IsDeleted => false;

        public override string ToString() => $"{Reference}: {Title} [" + string.Join(",", Jobs.Select(x => x.Key)) + "]";
    }
}