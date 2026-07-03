using System.Text.Json.Serialization;
using Azure.Core.Serialization;
using Azure.Search.Documents.Indexes;
using Microsoft.Spatial;

namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// A composite field that represents the Azure job location fields
    /// </summary>
    /// <remarks>
    /// See https://docs.microsoft.com/en-us/azure/search/search-howto-complex-data-types?tabs=complex-type-portal
    /// </remarks>
    public sealed class AzureJobLocation
    {
        /// <summary>
        /// A general field used to identify the location
        /// </summary>
        [SimpleField()]
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets the city or town name
        /// </summary>
        [SearchableField(IsFilterable = true, IsFacetable = true)]
        public string? City { get; set; }

        /// <summary>
        /// Gets the region or state
        /// </summary>
        [SearchableField(IsFilterable = true, IsFacetable = true)]
        public string? Region { get; set; }

        /// <summary>
        /// Gets the country name
        /// </summary>
        [SearchableField(IsFilterable = true, IsFacetable = true)]
        public string? Country { get; set; }

        /// <summary>
        /// Gets the ISO2 country code
        /// </summary>
        [SearchableField(IsFilterable = true)]
        public string? CountryCode { get; set; }

        /// <summary>
        /// Gets any other address details
        /// </summary>
        [SimpleField()]
        public string? Address { get; set; }

        /// <summary>
        /// Gets the postcode or zip code
        /// </summary>
        [SimpleField()]
        public string? PostalCode { get; set; }

        /// <summary>
        /// Gets the lat / lng of the job, if set
        /// </summary>
        [JsonConverter(typeof(MicrosoftSpatialGeoJsonConverter))]
        [SimpleField(IsFilterable = true, IsSortable = false)]
        public GeographyPoint? LocationPoint { get; set; }

        /// <summary>
        /// Optional per-culture display overrides. Empty by default — populated only when
        /// a site enables multilingual location display via <see cref="MultilingualSearchOptions"/>.
        /// Filters keep using the canonical <see cref="City"/> / <see cref="Region"/> /
        /// <see cref="Country"/> fields, so facet counts stay accurate regardless of culture.
        /// </summary>
        public AzureJobLocationLocalization[] Localizations { get; set; } = [];

        public override string ToString()
        {
            string loc = $"{this.City} {this.Region} {this.Country}";

            if (this.LocationPoint != null)
            {
                loc += $" ({this.LocationPoint?.Latitude},{this.LocationPoint?.Longitude})";
            }

            return loc;
        }

        /// <summary>
        /// Gets an empty location
        /// </summary>
        /// <returns></returns>
        /// <remarks>Used to avoid null refs</remarks>
        public static AzureJobLocation Empty() => EmptyLocation;


        private static readonly AzureJobLocation EmptyLocation = new()
        {
            Identifier = "Empty",
            City = "[Unknown]"
        };
    }
}
