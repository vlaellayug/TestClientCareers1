namespace Ph.Ats.SuccessFactors.Config
{
    /// <summary>
    /// A form section that owns a contiguous set of fields. The section's identifier
    /// (<see cref="Section"/>) doubles as the FE-facing section id and the lookup key
    /// for Umbraco-sourced heading / copy in
    /// <c>ApplicationFormContentDto.Sections</c>.
    /// </summary>
    /// <remarks>
    /// Mirrors <c>IcimsSectionDefinition</c> so editors familiar with one config understand
    /// the other. SuccessFactors sections are not conditional today, so there is no
    /// <c>Match</c> clause — every configured section is always active.
    /// </remarks>
    public sealed class SuccessFactorsSectionDefinition
    {
        /// <summary>
        /// FE-facing section identifier. Also the key used to look up the section's
        /// Umbraco-sourced heading / copy.
        /// </summary>
        public required string Section { get; set; }

        /// <summary>
        /// Optional ordering value used by the form builder when emitting sections.
        /// Currently unused — the SF form builder uses canonical orders for the built-in
        /// section ids and ignores per-section overrides. Reserved for future custom
        /// sections.
        /// </summary>
        public int? Order { get; set; }

        /// <summary>
        /// Fields rendered inside this section. Each field's <see cref="SuccessFactorsExtraFieldDefinition.Stage"/>
        /// still drives submission routing (candidate vs. job application OData entities) —
        /// the section the field sits under controls only where it renders.
        /// </summary>
        public List<SuccessFactorsExtraFieldDefinition> Fields { get; set; } = new();

        // Canonical built-in section identifiers. The form builder uses these to merge
        // configured extras with the metadata-driven core fields.
        public const string Candidate = "candidate";
        public const string JobApplicationDetails = "jobApplicationDetails";
        public const string DataProtection = "dataProtection";
    }
}
