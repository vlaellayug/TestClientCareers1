using Ph.Rest;
using System.ComponentModel.DataAnnotations;

namespace Ph.Azure.Search
{
    /// <summary>
    /// Azure search configuration
    /// </summary>
    public sealed class AzureSearchConfig : IRestConfig
    {
        public const string ConfigSectionName = "AzureSearch";

        /// <summary>
        /// Gets the search endpoint
        /// </summary>
        public Uri SearchServiceEndPoint { get; set; } = new Uri("https://ph-beamery-free-uksouth.search.windows.net");

        /// <summary>
        /// Gets the admin API key
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public string AdminApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets the query API key
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public string QueryApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets the search index name
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public string IndexName { get; set; } = string.Empty;

        /// <summary>
        /// Gets the batch upload size
        /// </summary>
        [Range(1, 1000, ErrorMessage = "Value for {0} must be between {1} and {2}.")]
        public int BatchSize { get; set; } = 750;

        /// <summary>
        /// Gets the name of the service
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public string ServiceName { get; set; } = "Azure Search";

        /// <summary>
        /// Gets the base URL for REST API requests
        /// </summary>
        public Uri ApiBaseUri => this.SearchServiceEndPoint;

        /// <summary>
        /// Gets the API version for REST requests
        /// </summary>
        [Required(AllowEmptyStrings = false)]
        public string ApiVersion { get; set; } = "2024-03-01-Preview";

        /// <summary>
        /// Gets the path to the synonym map file
        /// </summary>
        public string SynonymMapPath { get; set; } = "/App_Plugins/Synonyms/DefaultMap_V10.txt";

        /// <summary>
        /// Gets whether to enable the spell check for job searches
        /// </summary>
        /// <remarks>
        /// See https://learn.microsoft.com/en-us/azure/search/speller-how-to-add
        /// </remarks>
        public bool EnableSpellCheck { get; set; }

        /// <summary>
        /// Gets the language used when spell check is enabled
        /// </summary>
        public string SpellSpellCheckLanguage { get; set; } = "en";

        /// <summary>
        /// Gets whether we are adding the distance scoring function when geocoding is enabled and we want to sort by distance
        /// </summary>
        public bool UseDistanceScoring { get; set; } = false;

        /// <summary>
        /// Gets whether to use Azure Search facets for filter values with counts
        /// When true, filter values will include counts from facets (hybrid approach with lookups)
        /// When false, filter values come only from JSON lookups (no counts)
        /// </summary>
        public bool UseFacetsForFilters { get; set; } = false;

        /// <summary>
        /// Gets or sets whether to use culture-specific fields for multilingual content.
        /// When enabled, culture-specific fields (e.g., Title_Es, Description_Es) are retrieved
        /// from Azure Search and substituted for display based on Accept-Language header.
        /// Defaults to false for backward compatibility.
        /// </summary>
        public bool UseCultureSpecificFields { get; set; } = false;
    }
}
