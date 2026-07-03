using Azure.Search.Documents.Indexes;

namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// Per-culture display overrides for an <see cref="AzureJobLocation"/>.
    /// Stored alongside the location itself so the structural relationship
    /// (which translation goes with which location, including its lat/lng) is preserved.
    /// </summary>
    /// <remarks>
    /// These values are display-only. Filters always run against the canonical
    /// <see cref="AzureJobLocation.City"/> / <see cref="AzureJobLocation.Region"/> /
    /// <see cref="AzureJobLocation.Country"/> fields.
    /// </remarks>
    public sealed class AzureJobLocationLocalization
    {
        /// <summary>
        /// Culture key for this entry (base language code or region-specific).
        /// </summary>
        [SimpleField(IsFilterable = true)]
        public string Culture { get; set; } = string.Empty;

        /// <summary>
        /// Localised city name. Null leaves the canonical value untouched.
        /// </summary>
        [SimpleField]
        public string? City { get; set; }

        /// <summary>
        /// Localised region/state name. Null leaves the canonical value untouched.
        /// </summary>
        [SimpleField]
        public string? Region { get; set; }

        /// <summary>
        /// Localised country name. Null leaves the canonical value untouched.
        /// </summary>
        [SimpleField]
        public string? Country { get; set; }
    }
}
