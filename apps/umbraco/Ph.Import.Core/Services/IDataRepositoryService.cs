using Ph.BasePackage.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// The service responsible for updating, fetching and deleting jobs from the underlying storage service (eg. Azure Index or GTS)
    /// </summary>
    /// <remarks>The type T is your job type you are storing eg. AzureJob or GTS job</remarks>
    public interface IDataRespositoryService<T> where T : class
    {
        /// <summary>
        /// Deletes the content with the given IDs
        /// </summary>
        /// <param name="ids">The list of content IDs to delete</param>
        /// <returns>An alert</returns>
        Task<AlertModel> DeleteContent(List<string> ids, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all content so we can compare them with the content from the external system. This needs only minimal fields (ID, Hash etc)
        /// </summary>
        /// <returns>A list of content</returns>
        Task<List<T>> GetAllContentForComparison(CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all content. This normally gets all fields.
        /// </summary>
        /// <returns>A list of content</returns>
        Task<List<T>> GetAllContent(CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates the existing content in the list
        /// </summary>
        /// <param name="content">The list of content to update</param>
        /// <returns>An alert</returns>
        Task<AlertModel> UpdateContent(List<T> content, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates the new content in the list
        /// </summary>
        /// <param name="content">The list of content to create</param>
        /// <returns>An alert</returns>
        Task<AlertModel> CreateContent(List<T> content, CancellationToken cancellationToken = default);
    }
}