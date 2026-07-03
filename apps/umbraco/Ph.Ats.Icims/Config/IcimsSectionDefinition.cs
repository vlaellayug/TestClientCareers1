namespace Ph.Ats.Icims.Config
{
    /// <summary>
    /// A form section that owns a contiguous set of fields. The section's identifier
    /// (<see cref="Section"/>) doubles as the FE-facing section id and the lookup key
    /// for Umbraco-sourced heading / copy in
    /// <c>ApplicationFormContentDto.Sections</c>.
    /// </summary>
    /// <remarks>
    /// A section with an empty <see cref="Match"/> list is always active. A section
    /// with predicates is conditional: every predicate must evaluate true against the
    /// resolved job's <c>JobAttributes</c> for the section (and its fields) to surface.
    /// This is the unified replacement for the old flat <c>Fields[]</c> +
    /// <c>ConditionalSections[]</c> shape — a conditional section is just a section
    /// with a <c>Match</c> clause.
    /// </remarks>
    public sealed class IcimsSectionDefinition
    {
        /// <summary>
        /// FE-facing section identifier. Also the key used to look up the section's
        /// Umbraco-sourced heading / copy.
        /// </summary>
        public required string Section { get; set; }

        /// <summary>
        /// Optional ordering value used by the form builder when emitting sections.
        /// Lower numbers render first. Built-in sections (cv, candidate, screening,
        /// voluntaryDisclosures, dataProtection) have canonical orders that are used
        /// when <see cref="Order"/> is null.
        /// </summary>
        public int? Order { get; set; }

        /// <summary>
        /// Predicates AND-ed together. Empty list ⇒ section is always active. With
        /// predicates, every predicate must evaluate true against the job's
        /// <c>JobAttributes</c> for the section to surface on the form.
        /// </summary>
        public List<IcimsJobMetadataPredicate> Match { get; set; } = new();

        /// <summary>
        /// Fields rendered inside this section.
        /// </summary>
        public List<IcimsExtraFieldDefinition> Fields { get; set; } = new();

        // Canonical built-in section identifiers. Custom section ids (e.g. "usVisa",
        // "brazilIntern") are perfectly valid — these constants exist so the form
        // builder and consumers can refer to the well-known sections without string
        // literals.
        public const string Cv = "cv";
        public const string Candidate = "candidate";
        public const string Screening = "screening";
        public const string VoluntaryDisclosures = "voluntaryDisclosures";
        public const string DataProtection = "dataProtection";
    }
}
