using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.SignalR;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Base class used for persisting lookup data to disk as JSON files, and managing the cache folder. 
    /// The lookups are used to populate the filter options in the UI, so they need to be written to disk for the front-end to consume.
    /// </summary>
    public abstract class LookupDiskCacheServiceBase
    {
        private string? lookupFolderPath;
        private readonly SemaphoreSlim _folderLock = new(1, 1);
        private static readonly JsonSerializerOptions DefaultJsonOptions = new() { WriteIndented = true };

        protected readonly IOptions<ImportConfig> importConfig;
        protected readonly ILogger logger;
        protected readonly IImportHubClientService hubClientService;
        protected readonly IWebHostEnvironment webHostEnvironment;
        protected readonly AppCaches appCaches;

        protected virtual JsonSerializerOptions JsonOptions { get; set; } = DefaultJsonOptions;

        protected LookupDiskCacheServiceBase(IOptions<ImportConfig> importConfigOptions, ILogger logger, IImportHubClientService hubClientService, IWebHostEnvironment webHostEnvironment, AppCaches appCaches)
        {
            this.importConfig = importConfigOptions;
            this.logger = logger;
            this.hubClientService = hubClientService;
            this.webHostEnvironment = webHostEnvironment;
            this.appCaches = appCaches;
        }

        /// <summary>
        /// Adds a value to a list if it does not already exist and isn't empty
        /// </summary>
        /// <param name="list">The list to add to</param>
        /// <param name="value">The value to be added, when not null or empty</param>
        protected static void AddToList(HashSet<string> list, string? value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                list.Add(value);
            }
        }

        /// <summary>
        /// Adds a list of values to a list if they do not already exist and aren't empty
        /// </summary>
        /// <param name="list">The list to add to</param>
        /// <param name="values">The multiple values to add</param>
        protected static void AddToList(HashSet<string> list, IEnumerable<string?>? values)
        {
            if (values != null)
            {
                foreach (var value in values)
                {
                    AddToList(list, value);
                }
            }
        }

        /// <summary>
        /// Adds a key and value to the mapping dictionary if neither are empty. These are unique.
        /// </summary>The dictionary map to add to</param>
        /// <param name="key">The key - if it doesn't exist it is created</param>
        /// <param name="value">The value to add to the key</param>
        protected static void AddToMapping(Dictionary<string, HashSet<string>> mapping, string? key, string? value)
        {
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(value))
            {
                return;
            }

            if (!mapping.TryGetValue(key, out var set))
            {
                set = [];
                mapping[key] = set;
            }

            set.Add(value);
        }

        /// <summary>
        /// Writes the passed in list as JSON to disk, using the given filename
        /// </summary>
        /// <param name="lookupFolderPath">The cache folder path</param>
        /// <param name="fileName">The filename</param>
        /// <param name="data">The list data to write</param>
        /// <typeparam name="V">The type of the list data</typeparam>
        /// <returns>An alert</returns>
        public virtual Task<AlertModel> WriteListAsJsonAsync<V>(string lookupFolderPath, string fileName, IEnumerable<V> data, CancellationToken cancellationToken = default)
        {
            data ??= [];
            var count = data is ICollection<V> coll ? coll.Count : data.Count();

            return WriteJsonToFileAsync(lookupFolderPath, fileName, data, count, $"Not written {fileName} lookups as collection was empty.", cancellationToken);
        }

        /// <summary>
        /// Writes the a passed in dictionary as JSON to disk, using the given filename
        /// </summary>
        /// <param name="lookupFolderPath">The cache folder path</param>
        /// <param name="fileName">The filename</param>
        /// <param name="data">The dicionary data to write</param>
        /// <typeparam name="K">The dictionary key type</typeparam>
        /// <typeparam name="V">The dictionary value type</typeparam>
        /// <returns>An alert</returns>
        public Task<AlertModel> WriteDictionaryAsJson<K, V>(string lookupFolderPath, string fileName, Dictionary<K, V> data, CancellationToken cancellationToken = default) where K : notnull
        {
            data ??= new Dictionary<K, V>();

            return WriteJsonToFileAsync(lookupFolderPath, fileName, data, data.Count, $"Not written {fileName} mapped lookups as the collection was empty", cancellationToken);
        }

        /// <summary>
        /// Helper to stream-serialize any object to a JSON file with error handling.
        /// </summary>
        private async Task<AlertModel> WriteJsonToFileAsync<TData>(string lookupFolderPath, string fileName, TData data, int count, string emptyWarningMessage, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentNullException(nameof(fileName));
            }

            if (string.IsNullOrEmpty(lookupFolderPath))
            {
                throw new ArgumentNullException(nameof(lookupFolderPath));
            }

            try
            {
                if (count > 0)
                {
                    var lookupsPath = Path.Combine(lookupFolderPath, fileName);

                    // Use the streaming helper, passing our custom JsonOptions
                    await IOHelper.WriteJsonWithRetriesAsync(lookupsPath, data, options: this.JsonOptions, cancellationToken: cancellationToken);

                    return new AlertModel(AlertType.Success, $"Written {count} entries to '{fileName}' as lookup disk cache.");
                }
                else
                {
                    return new AlertModel(AlertType.Warning, emptyWarningMessage);
                }
            }
            catch (IOException ex)
            {
                this.logger.LogError(ex, "IO Error writing JSON lookup file: {filename}", fileName);
                return new AlertModel(AlertType.Danger, $"IO Error writing JSON lookup file: {fileName}. Error was: {ex.Message}", exception: ex);
            }
            catch (JsonException ex) // serialization errors
            {
                this.logger.LogError(ex, "JSON Serialization Error writing lookup file: {filename}", fileName);
                return new AlertModel(AlertType.Danger, $"JSON Error creating lookup file: {fileName}. Error was: {ex.Message}", exception: ex);
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "General Error writing JSON lookup file: {filename}", fileName);
                return new AlertModel(AlertType.Danger, $"Error creating JSON lookup file: {fileName}. Error was: {ex.Message}", exception: ex);
            }
        }

        /// <summary>
        /// Method to create the cache folder, if not present, using the value in <see cref="ImportConfig.LookUpDirectory"/>
        /// If it's already been created it is just returned.
        /// If present, when first accessed, it deletes all the files in it first.
        /// </summary>
        /// <returns>A relative path</returns>
        /// <summary>
        /// Method to create the cache folder, if not present...
        /// </summary>
        public virtual async Task<string> CreateLookUpCacheFolder(CancellationToken cancellationToken = default)
        {
            // If it's already set, return fast (avoids the lock)
            if (lookupFolderPath != null)
            {
                return lookupFolderPath;
            }

            // Wait to enter the critical section
            await _folderLock.WaitAsync(cancellationToken);

            try
            {
                // Double-check (unlikely, but another thread might have set it)
                if (lookupFolderPath == null)
                {
                    var lookupFolder = webHostEnvironment.MapPathPhDataRoot(importConfig.Value.LookUpDirectory);
                    lookupFolder = Path.GetFullPath(lookupFolder);

                    if (!Directory.Exists(lookupFolder))
                    {
                        await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, "Lookup folder doesn't exist - creating it at " + lookupFolder), logger);
                        Directory.CreateDirectory(lookupFolder);
                    }
                    else
                    {
                        var di = new DirectoryInfo(lookupFolder);

                        if (di.Exists)
                        {
                            bool backupSucceeded = await BackupLookups(lookupFolder, cancellationToken);

                            if (backupSucceeded)
                            {
                                await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, "Backup successful. Clearing existing lookup files."), logger);

                                foreach (var file in di.GetFiles())
                                {
                                    try
                                    {
                                        file.Delete();
                                    }
                                    catch (Exception ex)
                                    {
                                        await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, "Error deleting existing look up file at " + file, exception: ex), logger);
                                    }
                                }
                            }
                            else
                            {
                                // Abort deletion if backup failed
                                logger.LogWarning("Backup failed or was aborted. Skipping deletion of existing lookup files to preserve last-known-good state.");
                                await hubClientService.LiveLogAsync(new AlertModel(AlertType.Warning, "Backup failed or was aborted. Skipping deletion of existing lookup files."), logger);
                            }
                        }
                    }

                    lookupFolderPath = lookupFolder;
                }
            }
            finally
            {
                // release the lock
                _folderLock.Release();
            }

            return lookupFolderPath;
        }

        protected async Task<bool> BackupLookups(string lookupFolderPath, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(lookupFolderPath))
            {
                logger.LogWarning("Lookup folder path is empty; aborting backup.");
                return false;
            }

            var normalized = Path.GetFullPath(lookupFolderPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

            var parentDirectory = Path.GetDirectoryName(normalized);
            var folderName = Path.GetFileName(normalized);

            if (string.IsNullOrEmpty(parentDirectory) || string.IsNullOrEmpty(folderName))
            {
                logger.LogWarning("Cannot determine parent ('{parent}') or folder name ('{name}') for {path}; aborting backup.", parentDirectory, folderName, normalized);
                return false;
            }

            var backupFolderName = $"{folderName}_Previous";
            var backupFolder = Path.Combine(parentDirectory, backupFolderName);
            var fullBackupFolder = Path.GetFullPath(backupFolder);

            // identical paths!
            if (fullBackupFolder.Equals(normalized, StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning("Backup folder and source folder are the same. Aborting backup.");
                return false;
            }

            try
            {
                await IOHelper.CopyDirectoryAsync(normalized, fullBackupFolder, overwrite: true, cancellationToken: cancellationToken);
                logger.LogInformation("Backed up Lookups folder to {folder}", fullBackupFolder);
                return true;
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("Lookup backup was cancelled.");
                return false;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating a backup copy of the lookups folder");
                return false;
            }
        }

        /// <summary>
        /// Used to clear lookups cached in memory (not disk)
        /// </summary>
        public virtual void ClearLookupMemoryCache()
        {
            appCaches.RuntimeCache.ClearByKey(this.importConfig.Value.LookupCacheKeyPrefix);
        }
    }
}
