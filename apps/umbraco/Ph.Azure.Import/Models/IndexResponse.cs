using Azure.Search.Documents.Indexes.Models;

namespace Ph.Azure.Import.Models
{
    /// <summary>
    /// Represents a response to query if there is an Azure Search index
    /// </summary>
    public sealed class IndexResponse
    {
        public SearchIndex? Index { get; set; }

        public bool HasIndex => this.Index != null;

        public string? Error { get; set; }
    }
}
