using System.Linq.Expressions;
using Ph.BasePackage.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Represents a service for managing cached content files
    /// </summary>
    public interface ICacheManagementService<T> where T : class
    {
        string CreateCacheFolder(string folderName);

        Task<bool> DeleteCachedContentAsync(string identifier, CancellationToken cancellationToken = default);

        Task<bool> DeleteCachedRelatedContentAsync(string identifier, TimeSpan? olderThan = null, CancellationToken cancellationToken = default);

        string GetCacheFolderNameFor(string id);

        string GetCacheRootFolder();

        string GetPathToCachedContent(string id, string folder);

        string GetAbsolutePathToCachedContent(string id);

        string GetPathToCachedRelatedContent(string id, string folder);

        string GetAbsolutePathToCachedRelatedContent(string id);

        string GetPathToCachedApplicationForm(string id, string folder, string? languageCode);

        string GetAbsolutePathToCachedApplicationForm(string id, string? languageCode);

        IReadOnlyList<string> GetAbsolutePathsToCachedApplicationForms(string id);

        Task<bool> DeleteCachedApplicationFormsAsync(string identifier, CancellationToken cancellationToken = default);

        string MapToContentCachePath(string relativePath);

        List<string> GetCachedContentIds();

        Task<List<AlertModel>> VerifyCacheAsync(List<T> content, Expression<Func<T, string>> selector, CancellationToken cancellationToken = default);

    }
}
