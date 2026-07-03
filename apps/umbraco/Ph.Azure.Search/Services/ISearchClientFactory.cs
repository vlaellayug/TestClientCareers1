using Azure.Search.Documents;

namespace Ph.Azure.Search.Services
{
    /// <summary>
    /// Used to construct the Azure Search client
    /// </summary>
    public interface ISearchClientFactory
    {
        /// <summary>
        /// Gets the current Azure Search client
        /// </summary>
        SearchClient SearchClient { get; }
    }
}