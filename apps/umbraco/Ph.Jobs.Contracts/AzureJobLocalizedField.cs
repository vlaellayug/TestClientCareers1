using Azure.Search.Documents.Indexes;

namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// Holds a single (field, culture, value) entry for multilingual job content.
    /// Stored as a complex collection on <see cref="AzureJobResult"/> so a site can
    /// declare any number of localised fields and cultures without the index schema
    /// growing per language.
    /// </summary>
    /// <remarks>
    /// <see cref="Value"/> is searchable but uses the index's default analyzer. Sites
    /// that need per-language stemming should declare suffixed properties on a derived
    /// model (e.g. <c>Title_De</c>) — those are still resolved by
    /// <see cref="Extensions.AzureJobCultureExtensions"/>.
    /// </remarks>
    public sealed class AzureJobLocalizedField
    {
        /// <summary>
        /// Gets or sets the base field name this entry localises (e.g. "Title", "Description").
        /// </summary>
        [SimpleField(IsFilterable = true)]
        public string Field { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the culture key for this entry. Use either a base language code
        /// ("es") or a region-specific code ("es-ES"); resolution falls back from
        /// region-specific to base language.
        /// </summary>
        [SimpleField(IsFilterable = true)]
        public string Culture { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the localised value for the field/culture pair.
        /// </summary>
        [SearchableField]
        public string Value { get; set; } = string.Empty;
    }
}
