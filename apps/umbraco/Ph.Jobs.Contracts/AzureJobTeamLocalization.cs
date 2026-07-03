using Azure.Search.Documents.Indexes;

namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// Per-culture display overrides for an <see cref="AzureJobTeam"/>.
    /// Stored alongside the team itself so the structural relationship
    /// (which translation goes with which team) is preserved.
    /// </summary>
    /// <remarks>
    /// These values are display-only. Filters always run against the canonical
    /// <see cref="AzureJobTeam.Name"/> / <see cref="AzureJobTeam.SubTeam"/> fields.
    /// </remarks>
    public sealed class AzureJobTeamLocalization
    {
        /// <summary>
        /// Culture key for this entry (base language code or region-specific).
        /// </summary>
        [SimpleField(IsFilterable = true)]
        public string Culture { get; set; } = string.Empty;

        /// <summary>
        /// Localised team name. Null leaves the canonical value untouched.
        /// </summary>
        [SimpleField]
        public string? Name { get; set; }

        /// <summary>
        /// Localised sub-team name. Null leaves the canonical value untouched.
        /// </summary>
        [SimpleField]
        public string? SubTeam { get; set; }
    }
}
