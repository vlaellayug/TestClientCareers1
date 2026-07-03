using System.Text.Json.Serialization;
using Ph.Jobs.Contracts;

namespace Ph.Azure.Search.Models
{
    /// <summary>
    /// Represents a response from the Azure rest service that wraps the data in the Value property
    /// </summary>
    /// <typeparam name="T">The vacancy type to map</typeparam>
    public sealed class AzureRestResponse<T> where T : AzureJobBase
    {
        /// <summary>
        /// Represents the request query context
        /// </summary>
        [JsonPropertyName("@odata.context")]
        public string? OdataContext { get; set; }

        /// <summary>
        /// Gets the actual results as a list
        /// </summary>
        [JsonPropertyName("value")]
        public List<T> Value { get; set; } = [];

        /// <summary>
        /// Gets the link for the next set of results when paginated
        /// </summary>
        [JsonPropertyName("@odata.nextLink")]
        public string? OdataNextLink { get; set; }
    }
}
