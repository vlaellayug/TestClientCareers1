using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Ph.Import.Core.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Represents an interface for a service that can manage the content between the storage system and the external system
    /// </summary>
    /// <typeparam name="T">The type of the content being stored in the local storage system</typeparam>
    public interface IContentManagementService<T, N> where T : class where N : class, INewContent
    {
        Task<T?> CreateContentFromAsync(N content, List<AlertModel> alerts, CancellationToken cancellationToken = default);

        Task<ContentCrudData<T, INewContent>> CreateCrudContentMapAsync(ContentUpdateResult contentUpdateResult, bool forceUpdate = false, CancellationToken cancellationToken = default, bool bypassSummarySkipRequested = false, bool manualTrigger = false);

        Task CreateNewContentAsync(ContentCrudData<T, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default);

        Task UpdateExistingContentAsync(ContentCrudData<T, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default);

        Task DeleteExpiredContentAsync(ContentCrudData<T, INewContent> crudData, List<AlertModel> messages, CancellationToken cancellationToken = default);

        Task DeleteExpiredContentIdsAsync(List<string> ids, List<AlertModel> messages, CancellationToken cancellationToken = default);

        bool HasTheSameHash(T currentContent, INewContent newContent);

        Task<ContentUpdateResult> PerformContentUpdateAsync(ContentCrudData<T, INewContent> crudData, CancellationToken cancellationToken = default);

        Task RunImportAndUpdateContentAsync(ContentUpdateResult result, bool forceUpdate = false, CancellationToken cancellationToken = default, bool bypassSummarySkipRequested = false, bool manualTrigger = false);
    }
}