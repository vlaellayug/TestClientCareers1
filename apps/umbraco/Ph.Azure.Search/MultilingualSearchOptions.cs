using Ph.Jobs.Contracts;

namespace Ph.Azure.Search
{
    /// <summary>
    /// Opt-in configuration that enables multilingual job search.
    /// When <see cref="Enabled"/> is false (the default) all behaviour is identical to
    /// a single-language site — no fields are selected, substituted, or translated.
    /// </summary>
    public sealed class MultilingualSearchOptions
    {
        public const string ConfigSectionName = "Multilingual";

        /// <summary>
        /// Gets or sets whether multilingual behaviour is active.
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Gets or sets the default culture used when no <c>Accept-Language</c> is supplied.
        /// </summary>
        public string DefaultCulture { get; set; } = "en-US";

        /// <summary>
        /// Gets or sets the cultures the site supports. Replaces the previous hardcoded
        /// language whitelist. Accepts base codes ("es") or region-specific codes ("es-ES").
        /// </summary>
        public string[] SupportedCultures { get; set; } = [];

        /// <summary>
        /// Gets or sets the names of fields on <see cref="Jobs.Contracts.AzureJobResult"/> /
        /// <see cref="Jobs.Contracts.AzureJob"/> that have localised variants and should be
        /// substituted for display when a culture is requested.
        /// </summary>
        public string[] LocalizedDisplayFields { get; set; } = [];

        /// <summary>
        /// Gets or sets the subset of facetable fields that should also surface translated
        /// lookup labels. Each entry must match a known lookup name (e.g. "ContractType").
        /// </summary>
        public string[] LocalizedFacetFields { get; set; } = [];

        /// <summary>
        /// When true, <see cref="AzureJobTeam.Name"/> and
        /// <see cref="AzureJobTeam.SubTeam"/> are substituted from the team's
        /// <see cref="AzureJobTeam.Localizations"/> collection at the API boundary
        /// before results are returned.
        /// </summary>
        public bool LocalizeTeamDisplay { get; set; } = false;

        /// <summary>
        /// When true, <see cref="AzureJobLocation.City"/>,
        /// <see cref="AzureJobLocation.Region"/>, and
        /// <see cref="AzureJobLocation.Country"/> are substituted from the location's
        /// <see cref="AzureJobLocation.Localizations"/> collection at the API boundary
        /// before results are returned.
        /// </summary>
        public bool LocalizeLocationDisplay { get; set; } = false;
    }
}
