using System.Linq.Expressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Used to manage the content cache on disk (such as cached JSON for jobs)
    /// </summary>
    /// <typeparam name="T">The type of the content</typeparam>
    public abstract class CacheManagementServiceBase<T> : ICacheManagementService<T> where T : class
    {
        private readonly IOptions<ImportConfig> importConfig;
        private readonly ILogger<CacheManagementServiceBase<T>> logger;
        private readonly IWebHostEnvironment webHostEnvironment;

        public CacheManagementServiceBase(IOptions<ImportConfig> importConfigOpts, ILogger<CacheManagementServiceBase<T>> logger, IWebHostEnvironment webHostEnvironment)
        {
            this.importConfig = importConfigOpts;
            this.logger = logger;
            this.webHostEnvironment = webHostEnvironment;
        }

        /// <summary>
        /// Gets the root folder where we stored cached jobs (based on <see cref="ImportConfig.JobCacheDirectory"/>)
        /// </summary>
        /// <returns></returns>
        public virtual string GetCacheRootFolder()
        {
            return MapToContentCachePath(importConfig.Value.JobCacheDirectory);
        }

        /// <summary>
        /// Gets the relative path to the cached content
        /// </summary>
        /// <param name="id">The content Id</param>
        /// <param name="folder">The containing folder</param>
        /// <returns>The relative path</returns>
        public virtual string GetPathToCachedContent(string id, string folder)
        {
            return Path.Combine(importConfig.Value.JobCacheDirectory, folder, id + ".json");
        }

        /// <summary>
        /// Gets the absolute path to the cached content
        /// </summary>
        /// <param name="id">The content Id</param>
        /// <returns>The full path</returns>
        public virtual string GetAbsolutePathToCachedContent(string id)
        {
            return webHostEnvironment.MapPathPhDataRoot(GetPathToCachedContent(id, GetCacheFolderNameFor(id)));
        }

        /// <summary>
        /// Gets the relative path to the related content
        /// </summary>
        /// <param name="id">The content Id</param>
        /// <param name="folder">The containing folder</param>
        /// <returns>The relative path</returns>
        public virtual string GetPathToCachedRelatedContent(string id, string folder) => Path.Combine(importConfig.Value.JobCacheDirectory, folder, id + ".related.json");

        /// <summary>
        /// Gets the absolute path to the cached related content
        /// </summary>
        /// <param name="id">The content Id</param>
        /// <returns>The full path</returns>
        public virtual string GetAbsolutePathToCachedRelatedContent(string id) => webHostEnvironment.MapPathPhDataRoot(GetPathToCachedRelatedContent(id, GetCacheFolderNameFor(id)));

        public virtual string GetPathToCachedApplicationForm(string id, string folder, string? languageCode)
        {
            var language = GetApplicationFormLanguageToken(languageCode);
            return Path.Combine(importConfig.Value.JobCacheDirectory, folder, $"{id}.application-form.{language}.json");
        }

        public virtual string GetAbsolutePathToCachedApplicationForm(string id, string? languageCode)
        {
            return webHostEnvironment.MapPathPhDataRoot(GetPathToCachedApplicationForm(id, GetCacheFolderNameFor(id), languageCode));
        }

        /// <summary>
        /// Creates the cache folder if it doesn't already exist
        /// </summary>
        /// <param name="folderName">The name of the folder</param>
        /// <returns>The path</returns>
        public virtual string CreateCacheFolder(string folderName)
        {
            string directoryPath = webHostEnvironment.MapPathPhDataRoot(Path.Combine(importConfig.Value.JobCacheDirectory, folderName));

            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            return directoryPath;
        }

        /// <summary>
        /// Deletes the cached content based on the Id
        /// </summary>
        /// <remarks>
        /// Deletes any cached job, cached related jobs and cached application form definitions
        /// </remarks>
        /// <param name="identifier">The content Id</param>
        public virtual async Task<bool> DeleteCachedContentAsync(string identifier, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                return false;
            }

            string jobPath = this.GetAbsolutePathToCachedContent(identifier);

            // Type the tasks correctly
            Task<bool> deleteJobTask = BasePackage.Helpers.IOHelper.DeleteFileWithRetriesAsync(jobPath, cancellationToken: cancellationToken);
            Task<bool> deleteRelatedTask = DeleteCachedRelatedContentAsync(identifier, cancellationToken: cancellationToken);
            Task<bool> deleteApplicationFormsTask = DeleteCachedApplicationFormsAsync(identifier, cancellationToken: cancellationToken);

            // Wait for all deletion tasks to complete.
            await Task.WhenAll(deleteJobTask, deleteRelatedTask, deleteApplicationFormsTask);

            // Access the .Result property (safe, as WhenAll is complete)
            bool result = deleteJobTask.Result;

            if (result)
            {
                logger.LogDebug("Successfully deleted cached content {id}", identifier);
            }
            else
            {
                // This isn't an error; the file might just not have existed.
                logger.LogDebug("Cached content file not deleted (may not have existed): {id}", identifier);
            }

            return result;
        }

        /// <summary>
        /// Retrieves a read-only list of absolute file paths for cached application forms associated with a given ID.
        /// This method searches for files matching a specific naming convention within a designated cache folder.
        /// </summary>
        /// <param name="id">The unique identifier for the application forms to retrieve.</param>
        /// <returns>A read-only list of absolute file paths to the cached application forms. Returns an empty list if the ID is null or empty, the cache directory does not exist, or no matching files are found.</returns>
        public virtual IReadOnlyList<string> GetAbsolutePathsToCachedApplicationForms(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return [];
            }

            // Determine the expected absolute path for a default cached application form using the provided ID.
            // This path is used to infer the directory where cached forms are stored.
            var defaultPath = GetAbsolutePathToCachedApplicationForm(id, null);

            // Extract the directory name from the default path. If it's null (e.g., if defaultPath is just a filename),
            // fall back to the general cache root folder. This ensures we always have a directory to check.
            var folder = Path.GetDirectoryName(defaultPath) ?? GetCacheRootFolder();

            // Check if the determined cache folder actually exists on the file system.
            // If the directory doesn't exist, it means no cached forms can be present.
            if (!Directory.Exists(folder))
            {
                return [];
            }

            // Enumerate all files within the specified folder.
            // The search is limited to the top directory only (no subdirectories).
            // The search pattern "{id}.application-form.*.json" is used to find files that:
            // 1. Start with the provided ID.
            // 2. Contain ".application-form." as a literal string.
            // 3. Have any characters between ".application-form." and ".json".
            // 4. End with ".json".
            // This pattern is designed to capture versioned or uniquely identified application form cache files.
            return Directory
                .EnumerateFiles(folder, $"{id}.application-form.*.json", SearchOption.TopDirectoryOnly)
                // Ensure uniqueness of file paths, ignoring case differences. This prevents duplicate entries
                // if the file system is case-sensitive and files with identical names but different casing exist.
                .Distinct(StringComparer.OrdinalIgnoreCase)
                // Order the resulting file paths alphabetically, ignoring case. This provides a consistent
                // and predictable order for the returned list of cached forms.
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                // Convert the ordered sequence of file paths into a read-only list.
                .ToList();
        }

        /// <summary>
        /// Deletes cached application forms associated with a given identifier.
        /// This method iterates through all potential file paths for cached forms
        /// and attempts to delete each one. It logs success or failure for each deletion.
        /// </summary>
        /// <param name="identifier">The unique identifier for the application forms to be deleted.</param>
        /// <param name="cancellationToken">A cancellation token to observe for termination requests.</param>
        /// <returns>True if at least one form was successfully deleted, false otherwise.</returns>
        public virtual async Task<bool> DeleteCachedApplicationFormsAsync(string identifier, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                return false;
            }

            // Retrieve all absolute file paths that correspond to cached application forms for the given identifier.
            var formPaths = GetAbsolutePathsToCachedApplicationForms(identifier);
            var deletedAny = false; // Flag to track if any files were successfully deleted.

            // Iterate through each potential file path.
            foreach (var formPath in formPaths)
            {
                // Check if the file actually exists before attempting deletion to avoid unnecessary operations and potential errors.
                if (!File.Exists(formPath))
                {
                    continue; // Skip to the next path if the file doesn't exist.
                }

                // Attempt to delete the file, with built-in retry logic for robustness.
                var result = await BasePackage.Helpers.IOHelper.DeleteFileWithRetriesAsync(formPath, cancellationToken: cancellationToken);

                // Log the outcome of the deletion attempt.
                if (result)
                {
                    logger.LogDebug("Successfully deleted cached application form for {id} at {path}", identifier, formPath);
                    deletedAny = true; // Set the flag to true as at least one file was deleted.
                }
                else
                {
                    logger.LogWarning("Unable to delete cached application form for {id} at {path}", identifier, formPath);
                }
            }

            // Return whether any files were successfully deleted.
            return deletedAny;
        }

        /// <summary>
        /// Deletes the related jobs for a job based on the given identifier.
        /// </summary>
        /// <param name="identifier">The job identifier</param>
        /// <param name="olderThan">An optional timespan. Only deletes cached related jobs older than this time period.</param>
        /// <returns>True if the file was physically deleted; otherwise false.</returns>
        public virtual async Task<bool> DeleteCachedRelatedContentAsync(string identifier, TimeSpan? olderThan = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                return false;
            }

            var relatedJobPaths = GetAbsolutePathsToCachedRelatedContent(identifier);
            var deletedAny = false;

            foreach (var relatedJobsPath in relatedJobPaths)
            {
                if (!File.Exists(relatedJobsPath))
                {
                    continue;
                }

                if (olderThan.HasValue)
                {
                    var fileWriteTimeUtc = File.GetLastWriteTimeUtc(relatedJobsPath);

                    // More intuitive logic: "if the file is NOT older than the threshold, skip deletion"
                    if (fileWriteTimeUtc > DateTime.UtcNow.Subtract(olderThan.Value))
                    {
                        continue;
                    }
                }

                var result = await BasePackage.Helpers.IOHelper.DeleteFileWithRetriesAsync(relatedJobsPath, cancellationToken: cancellationToken);

                if (result)
                {
                    logger.LogDebug("Successfully deleted cached related content for {id} at {path}", identifier, relatedJobsPath);
                    deletedAny = true;
                }
                else
                {
                    logger.LogWarning("Unable to delete cached related content for {id} at {path}", identifier, relatedJobsPath);
                }
            }

            return deletedAny;
        }

        /// <summary>
        /// Gets the cache folder name for a particular Id
        /// </summary>
        /// <param name="id">The content Id</param>
        /// <returns>The folder name</returns>
        public virtual string GetCacheFolderNameFor(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return "_"; // Handle null/empty IDs
            }

            return id.Length >= 2
                ? id[^2..].ToLowerInvariant()
                : id.ToLowerInvariant();
        }

        /// <summary>
        /// Maps a relative path to the content cache path
        /// </summary>
        /// <param name="relativePath">The path to map</param>
        /// <returns></returns>
        public virtual string MapToContentCachePath(string relativePath)
        {
            return webHostEnvironment.MapPathPhDataRoot(relativePath);
        }

        /// <summary>
        /// Gets a list of the cached content Ids (based on the cached file names)
        /// </summary>
        public virtual List<string> GetCachedContentIds()
        {
            var cacheRootFolder = GetCacheRootFolder();

            if (string.IsNullOrEmpty(cacheRootFolder) || !Directory.Exists(cacheRootFolder))
            {
                return [];
            }

            // --- FIX: Use EnumerateFiles with AllDirectories for one fast I/O call ---
            var files = Directory.EnumerateFiles(cacheRootFolder, "*.json", SearchOption.AllDirectories);

            var jobIds = files
                .Where(file =>
                {
                    var fileName = Path.GetFileName(file);
                    return !fileName.EndsWith(".related.json", StringComparison.OrdinalIgnoreCase)
                        && !fileName.Contains(".related.", StringComparison.OrdinalIgnoreCase)
                        && !fileName.Contains(".application-form.", StringComparison.OrdinalIgnoreCase);
                })
                .Select(Path.GetFileNameWithoutExtension)
                .Where(id => id != null) // Avoid potential nulls from GetFileNameWithoutExtension
                .ToList();

            return jobIds!;
        }

        /// <summary>
        /// Used to verify the content cache against the content we have and purge any that shouldn't be cached any longer
        /// </summary>
        public virtual async Task<List<AlertModel>> VerifyCacheAsync(List<T> content, Expression<Func<T, string>> selector, CancellationToken cancellationToken = default)
        {
            Func<T, string> func = selector.Compile();

            var ids = content.Select(func).ToHashSet(StringComparer.OrdinalIgnoreCase);

            string contentName = importConfig.Value.ImportContentType;

            List<AlertModel> alerts =
            [
                new AlertModel(AlertType.Info, $"About to verify the {contentName} cache...")
            ];

            var cachedContentIds = GetCachedContentIds(); // Now fast and correct

            if (cachedContentIds.Count == 0)
            {
                alerts.Add(new AlertModel(AlertType.Warning, $"No {contentName}s were found in the {contentName} cache..."));
                return alerts;
            }

            int deletedCount = 0;
            int relatedDeletedCount = 0;
            var olderThanTimeSpan = TimeSpan.FromDays(3);

            foreach (string id in cachedContentIds)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    alerts.Add(new AlertModel(AlertType.Warning, "Cache verification was cancelled."));
                    break;
                }

                if (!ids.Contains(id))
                {
                    // If it's not in the current content then delete cached content
                    var deleted = await DeleteCachedContentAsync(id, cancellationToken);

                    if (deleted)
                    {
                        // No need to alert for every single one, this will be noisy.
                        deletedCount++;
                    }
                    else
                    {
                        alerts.Add(new AlertModel(AlertType.Warning, $"Failed to delete cached {contentName}: {id}"));
                    }
                }
                else
                {
                    // else it already exists, but we want to delete the cached *related* content older than this so they get regenerated and are "fresh"
                    var deleted = await DeleteCachedRelatedContentAsync(id, olderThanTimeSpan, cancellationToken: cancellationToken);
                    if (deleted)
                    {
                        relatedDeletedCount++;
                    }
                }
            }

            if (deletedCount > 0)
            {
                alerts.Add(new AlertModel(AlertType.Success, $"Deleted {deletedCount} stale cached {contentName}s."));
            }

            alerts.Add(new AlertModel(AlertType.Success, $"Finished verifying the {contentName} cache. Checked {cachedContentIds.Count} cached {contentName}s. Cleared {relatedDeletedCount} related {contentName}s older than {olderThanTimeSpan}."));

            return alerts;
        }

        private List<string> GetAbsolutePathsToCachedRelatedContent(string identifier)
        {
            var folder = Path.GetDirectoryName(GetAbsolutePathToCachedRelatedContent(identifier)) ?? GetCacheRootFolder();
            if (!Directory.Exists(folder))
            {
                return [GetAbsolutePathToCachedRelatedContent(identifier)];
            }

            var defaultPath = GetAbsolutePathToCachedRelatedContent(identifier);
            var culturePaths = Directory
                .EnumerateFiles(folder, $"{identifier}.related.*.json", SearchOption.TopDirectoryOnly)
                .ToList();

            culturePaths.Add(defaultPath);

            return culturePaths
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string GetApplicationFormLanguageToken(string? languageCode)
        {
            return string.IsNullOrWhiteSpace(languageCode)
                ? "default"
                : languageCode.Trim().ToLowerInvariant();
        }
    }
}
