using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.Geocoding.Models;

namespace Ph.Geocoding.Services
{
    /// <summary>
    /// Service for caching the geocoding results in memory that are persisted in a JSON file
    /// under <c>PhData/GeoCache</c>.
    /// </summary>
    public sealed class GeoJsonCacheService : IGeoCacheService
    {
        private ConcurrentDictionary<string, LocationAddress>? dictionaryCache;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly ILogger<GeoJsonCacheService> logger;
        private const string CacheFolder = "GeoCache";
        private const string CacheFile = "geocodingCache.json";

        public GeoJsonCacheService(IWebHostEnvironment webHostEnvironment, ILogger<GeoJsonCacheService> logger)
        {
            this.webHostEnvironment = webHostEnvironment;
            this.logger = logger;
        }

        /// <summary>
        /// Loads the cache from disk and anything in memory
        /// </summary>
        /// <param name="cancellationToken">A cancellation token</param>
        /// <returns>A dictionary of the cache (for inspection)</returns>
        public async Task<ConcurrentDictionary<string, LocationAddress>> LoadCacheAsync(CancellationToken cancellationToken = default)
        {
            var cachePath = GetCachePath();

            if (File.Exists(cachePath))
            {
                try
                {
                    await using FileStream openStream = new(cachePath, new FileStreamOptions
                    {
                        Access = FileAccess.Read,
                        Mode = FileMode.Open,
                        Share = FileShare.Read,
                        Options = FileOptions.Asynchronous | FileOptions.SequentialScan
                    });

                    var localCache = await JsonSerializer.DeserializeAsync<Dictionary<string, LocationAddress>>(openStream, cancellationToken: cancellationToken);

                    if (localCache != null)
                    {
                        dictionaryCache ??= new ConcurrentDictionary<string, LocationAddress>();

                        foreach (KeyValuePair<string, LocationAddress> item in localCache)
                        {
                            if (item.Key != null && item.Value != null)
                            {
                                dictionaryCache.TryAdd(item.Key, item.Value);
                            }
                        }
                    }
                }
                // Cancellation is not a "real" error - rethrow so the caller can stop cleanly
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (JsonException ex)
                {
                    // A corrupt cache file would otherwise fail on every load. Delete it so the cache self-heals.
                    logger.LogError(ex, "Geo JSON cache at {path} is corrupt - deleting it so it can be rebuilt", cachePath);
                    await IOHelper.DeleteFileWithRetriesAsync(cachePath, cancellationToken: cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error loading Geo JSON cache from {path}", cachePath);
                }
            }

            dictionaryCache ??= new ConcurrentDictionary<string, LocationAddress>();

            return dictionaryCache;
        }

        /// <summary>
        /// Adds a value to the cache if it doesn't already exist using the address as the key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="address">The address to add</param>
        public void AddToCache(string key, LocationAddress address)
        {
            if (!string.IsNullOrEmpty(key) && address != null)
            {
                dictionaryCache ??= new ConcurrentDictionary<string, LocationAddress>();
                dictionaryCache.TryAdd(key, address);
            }
        }

        /// <summary>
        /// Attempts to retrieve a value from the cache
        /// </summary>
        /// <param name="key">The address to retrieve</param>
        /// <param name="address">The location details</param>
        /// <returns>True if found; otherwise false</returns>
        public bool TryGetFromCache(string key, [NotNullWhen(returnValue: true)] out LocationAddress? address)
        {
            if (dictionaryCache == null || string.IsNullOrEmpty(key))
            {
                address = null;
                return false;
            }

            return dictionaryCache.TryGetValue(key, out address);
        }

        /// <summary>
        /// Saves the cache to disk as JSON. The write is atomic: the cache is serialised to a temporary
        /// file which then replaces the live file, so an interrupted save cannot corrupt the cache.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token</param>
        public async Task SaveCacheAsync(CancellationToken cancellationToken = default)
        {
            // Nothing to persist - avoid writing a literal "null" to disk.
            if (dictionaryCache == null)
            {
                return;
            }

            var cachePath = GetCachePath();
            var tempPath = cachePath + ".tmp";

            try
            {
                await IOHelper.WriteJsonWithRetriesAsync(tempPath, dictionaryCache, cancellationToken: cancellationToken);

                // Atomic replace so readers never see a half-written file.
                File.Move(tempPath, cachePath, overwrite: true);
            }
            // Cancellation is not a "real" error - rethrow so the caller can stop cleanly
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error saving Geo JSON cache to disk at {path}", cachePath);
                await IOHelper.DeleteFileWithRetriesAsync(tempPath, cancellationToken: cancellationToken);
            }
        }

        /// <inheritdoc />
        public string CacheDirectory => webHostEnvironment.MapPathPhDataRoot(CacheFolder);

        /// <inheritdoc />
        public async Task<bool> DeleteCacheAsync(CancellationToken cancellationToken = default)
        {
            // Drop the in-memory copy too, otherwise a subsequent SaveCache would just rewrite the file.
            dictionaryCache = null;

            var cachePath = GetCachePath();
            var deleted = await IOHelper.DeleteFileWithRetriesAsync(cachePath, cancellationToken: cancellationToken);

            if (!deleted)
            {
                logger.LogWarning("Failed to delete the Geo cache file at {path}", cachePath);
            }

            return deleted;
        }

        /// <summary>
        /// Resolves the absolute path to the cache file, ensuring the cache folder exists.
        /// </summary>
        private string GetCachePath()
        {
            var cacheFolder = webHostEnvironment.MapPathPhDataRoot(CacheFolder);
            Directory.CreateDirectory(cacheFolder);
            return Path.Combine(cacheFolder, CacheFile);
        }
    }
}
