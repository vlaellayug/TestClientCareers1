using Azure.Search.Documents.Indexes;

namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// A composite field that represents the Azure job teams fields
    /// </summary>
    /// <remarks>
    /// See https://docs.microsoft.com/en-us/azure/search/search-howto-complex-data-types?tabs=complex-type-portal
    /// </remarks>
    public sealed class AzureJobTeam
    {
        /// <summary>
        /// Gets the team name
        /// </summary>
        [SearchableField(IsFilterable = true, IsFacetable = true)]
        public string? Name { get; set; }

        /// <summary>
        /// Gets the optional sub team name
        /// </summary>
        [SearchableField(IsFilterable = true, IsFacetable = true)]
        public string? SubTeam { get; set; }

        /// <summary>
        /// Optional per-culture display overrides. Empty by default — populated only when
        /// a site enables multilingual team display via <see cref="MultilingualSearchOptions"/>.
        /// Filters keep using the canonical <see cref="Name"/> / <see cref="SubTeam"/> fields.
        /// </summary>
        public AzureJobTeamLocalization[] Localizations { get; set; } = [];

        public override string ToString()
        {
            return !string.IsNullOrEmpty(this.SubTeam) ? $"{this.Name}, {this.SubTeam}" : this.Name ?? string.Empty;
        }

        /// <summary>
        /// Gets an empty team
        /// </summary>
        /// <returns></returns>
        /// <remarks>Used to avoid null refs</remarks>
        public static AzureJobTeam Empty() => EmptyTeam;

        private static readonly AzureJobTeam EmptyTeam = new()
        {
            Name = "[Unknown]"
        };
    }
}
