namespace Ph.Ats.Icims.Config
{
    /// <summary>
    /// Hardcoded-by-config field map for the iCIMS Easy Apply form. Mirrors the SuccessFactors
    /// equivalent in shape so editors familiar with one config understand the other; differs
    /// only in the wrap modes and stage targets needed for iCIMS' JSON payloads.
    /// </summary>
    public sealed class IcimsExtraFieldsConfig
    {
        /// <summary>
        /// Form sections, each owning its own field list. Sections may be always-on
        /// (empty <see cref="IcimsSectionDefinition.Match"/>) or conditional (predicates
        /// against the resolved job's <c>JobAttributes</c>). Section ordering is
        /// controlled by <see cref="IcimsSectionDefinition.Order"/> with sensible
        /// defaults for the built-in section ids.
        /// </summary>
        public List<IcimsSectionDefinition> Sections { get; set; } = new();

        /// <summary>
        /// iCIMS-backed lookup data sources. Empty by default — most demographic
        /// listnodes use inline <see cref="IcimsExtraFieldDefinition.Options"/> instead.
        /// </summary>
        public List<IcimsExtraPicklistDefinition> Picklists { get; set; } = new();

        /// <summary>
        /// Tenant-configured static option lists exposed as named data sources.
        /// </summary>
        public List<IcimsExtraStaticDataSourceDefinition> StaticDataSources { get; set; } = new();

        /// <summary>
        /// Enumerates every field across every section, paired with the section it
        /// belongs to. Convenience for consumers that historically iterated a flat
        /// field list (validator, submission mapper).
        /// </summary>
        public IEnumerable<(IcimsSectionDefinition Section, IcimsExtraFieldDefinition Field)> AllFields() =>
            Sections.SelectMany(s => s.Fields.Select(f => (s, f)));
    }

    /// <summary>
    /// A picklist data source backed by an iCIMS listnode tree. Kept for parity with
    /// the SuccessFactors config — DiDi's current spec doesn't need any of these
    /// because the demographic listnodes are short enough to ship as inline options.
    /// </summary>
    public sealed class IcimsExtraPicklistDefinition
    {
        /// <summary>
        /// FE-facing data source key — the only handle a client can request. Raw
        /// iCIMS list-node ids are never accepted from the wire.
        /// </summary>
        public required string DataSourceRef { get; set; }

        /// <summary>
        /// iCIMS listnode parent id (e.g. <c>D31000</c>).
        /// </summary>
        public required string ListNodeId { get; set; }

        /// <summary>
        /// Whether the FE may cache results.
        /// </summary>
        public bool Cacheable { get; set; } = true;
    }

    /// <summary>
    /// A static data source exposed by name to the FE.
    /// </summary>
    public sealed class IcimsExtraStaticDataSourceDefinition
    {
        /// <summary>
        /// FE-facing data source key.
        /// </summary>
        public required string DataSourceRef { get; set; }

        /// <summary>
        /// Whether the FE may cache results.
        /// </summary>
        public bool Cacheable { get; set; } = true;

        /// <summary>
        /// Options to render.
        /// </summary>
        public List<IcimsExtraOptionDefinition> Options { get; set; } = new();
    }
}
