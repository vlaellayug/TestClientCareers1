using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes.Models;
using Azure.Search.Documents.Models;
using Ph.Jobs.Contracts;

namespace Ph.Azure.Search.Services
{
    /// <summary>
    /// Used to manage the Azure AI Search index
    /// </summary>
    public interface IIndexManagementService
    {
        Task<Response<SearchIndex>> CreateOrUpdateIndexAsync(bool allowIndexDowntime = false, bool onlyIfUnchanged = false, bool deleteFirst = false);

        Task<List<Response<IndexDocumentsResult>>> UploadDocumentsBatchedAsync(IEnumerable<AzureJob> jobVacancies, CancellationToken cancellationToken = default);

        /// <summary>
        /// Issues a batch of partial-update (<c>Merge</c>) actions that touch ONLY the fields present on
        /// <see cref="AzureJobTimestampPatch"/>. Used by the summary-skip pipeline to refresh
        /// <see cref="AzureJob.SourceUpdatedAt"/> without rewriting the document or triggering downstream
        /// notifications. The document key must already exist; Merge fails for missing documents.
        /// </summary>
        Task<List<Response<IndexDocumentsResult>>> MergeTimestampPatchesBatchedAsync(IEnumerable<AzureJobTimestampPatch> patches, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a collection of documents from an Azure Search index.
        /// </summary>
        /// <param name="ids">An enumerable collection of document IDs to delete.</param>
        /// <param name="options">Optional settings for the delete operation, such as whether to allow soft deletes.</param>
        /// <param name="cancellationToken">A cancellation token to observe for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="Response{IndexDocumentsResult}"/> indicating the outcome of the operation.</returns>
        Task<Response<IndexDocumentsResult>> DeleteDocumentsFromIndex(IEnumerable<string> ids, IndexDocumentsOptions? options = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the current index
        /// </summary>
        Task<Response<SearchIndex>> GetIndex();

        /// <summary>
        /// Gets stats for the current index
        /// </summary>
        /// <returns></returns>
        Task<Response<SearchIndexStatistics>> GetIndexStatistics();

        /// <summary>
        /// Gets the current index name
        /// </summary>
        /// <returns>The name of the configured index</returns>
        string GetIndexName();

        /// <summary>
        /// Gets the configured search service endpoint URL
        /// </summary>
        /// <returns>A URL</returns>
        string GetServiceEndpoint();

        /// <summary>
        /// Gets a list of index names
        /// </summary>
        /// <returns></returns>
        Task<IEnumerable<string>> GetAllIndexNames();

        /// <summary>
        /// Gets stats about the search service
        /// </summary>
        Task<Response<SearchServiceStatistics>> GetServiceStats();
    }
}