using System.Diagnostics.CodeAnalysis;
using Umbraco.Cms.Core.Cache;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extension methods for the Umbraco runtime cache. Any items added to this cache are automatically expired on publish.
    /// </summary>
    /// <remarks>
    /// The automatic clearing on publish requires a method in the ApplicationComposer to clear by key on ContentService_Published
    /// </remarks>
    public static class CacheExtensions
    {
        /// <summary>
        /// Gets the cache key prefix that is added to all these methods
        /// </summary>
        public const string UmbracoCacheKeyPrefix = "Ph.Umbraco.Cache.";

        /// <summary>
        /// Adds an item to the Umbraco cache. This cache is automatically cleared on publication of any node.
        /// </summary>
        /// <typeparam name="T">The type of the item</typeparam>
        /// <param name="cache">The cache</param>
        /// <param name="key">The unique identifier key</param>
        /// <param name="item">The item to be cached</param>
        /// <param name="minutes">Optional number of minutes to cache for (defaults to 60)</param>
        public static void AddToUmbracoCache<T>(this IAppPolicyCache cache, string key, T item, int minutes = 60)
        {
            cache.InsertCacheItem<T>(UmbracoCacheKeyPrefix + key, () => item, TimeSpan.FromMinutes(minutes));
        }

        /// <summary>
        /// Adds an item to the Umbraco runtime cache
        /// </summary>
        /// <typeparam name="T">The type of the item</typeparam>
        /// <param name="cache">The cache</param>
        /// <param name="key">The unique identifier key</param>
        /// <param name="item">The item to be cached</param>
        /// <param name="minutes">Optional number of minutes to cache for (defaults to 60)</param>
        public static void AddToCache<T>(this IAppPolicyCache cache, string key, T item, int minutes = 60)
        {
            cache.InsertCacheItem<T>(key, () => item, TimeSpan.FromMinutes(minutes));
        }

        /// <summary>
        /// Gets an item from the cache and uses an async lambda if the item is not found
        /// </summary>
        /// <typeparam name="T">The type of the item</typeparam>
        /// <param name="cache">The cache</param>
        /// <param name="key">The unique identifier key</param>
        /// <param name="query">The async query to execute only if the item cannot be retrieved</param>
        /// <param name="minutes">Optional number of minutes to cache for (defaults to 60)</param>
        /// <returns>Either the cached item or the result of the executed query</returns>
        public static async Task<T> GetCacheItemAsync<T>(this IAppPolicyCache cache, string key, Func<Task<T>> query, int minutes = 60)
        {
            var item = cache.GetCacheItem<T>(key);

            if (item != null)
            {
                return item;
            }

            var result = await query();

            cache.AddToCache<T>(key, result, minutes);

            return result;
        }

        /// <summary>
        /// Adds the results of a query to the Umbraco cache. This cache is automatically cleared on publication of any node.
        /// </summary>
        /// <typeparam name="T">The type of the item</typeparam>
        /// <param name="cache">The cache</param>
        /// <param name="key">The unique identifier key</param>
        /// <param name="query">The query to execute</param>
        /// <param name="minutes">Optional number of minutes to cache for (defaults to 60)</param>
        public static void AddToUmbracoCache<T>(this IAppPolicyCache cache, string key, Func<T> query, int minutes = 60)
        {
            ThrowIfKeyAndFuncAreNull<T>(key, query);
            cache.InsertCacheItem<T>(UmbracoCacheKeyPrefix + key, query, TimeSpan.FromMinutes(minutes));
        }

        /// <summary>
        /// Adds the results of the async query to the Umbraco cache. This cache is automatically cleared on publication of any node.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="cache">The cache</param>
        /// <param name="key">The unique identifier key</param>
        /// <param name="query">The async query to execute</param>
        /// <param name="minutes">Optional number of minutes to cache for (defaults to 60)</param>
        public static async Task AddToUmbracoCacheAsync<T>(this IAppPolicyCache cache, string key, Func<Task<T>> query, int minutes = 60)
        {
            var result = await query();
            cache.AddToCache<T>(UmbracoCacheKeyPrefix + key, result, minutes);
        }

        /// <summary>
        /// Gets an item from the Umbraco cache
        /// </summary>
        /// <typeparam name="T">The type of the item</typeparam>
        /// <param name="cache">The cache</param>
        /// <param name="key">The unique identifier key</param>
        /// <param name="query">The query to execute only if the item cannot be retrieved</param>
        /// <param name="minutes">Optional number of minutes to cache for (defaults to 60)</param>
        /// <returns>Either the cached item or the result of the executed query</returns>
        public static T? GetUmbracoCacheItem<T>(this IAppPolicyCache cache, string key, Func<T> query, int minutes = 60)
        {
            ThrowIfKeyAndFuncAreNull<T>(key, query);
            return cache.GetCacheItem<T>(UmbracoCacheKeyPrefix + key, query, TimeSpan.FromMinutes(minutes));
        }

        /// <summary>
        /// Gets an item from the Umbraco cache and uses an async lambda if the item is not found
        /// </summary>
        /// <typeparam name="T">The type of the item</typeparam>
        /// <param name="cache">The cache</param>
        /// <param name="key">The unique identifier key</param>
        /// <param name="query">The async query to execute only if the item cannot be retrieved</param>
        /// <param name="minutes">Optional number of minutes to cache for (defaults to 60)</param>
        /// <returns>Either the cached item or the result of the executed query</returns>
        public static async Task<T> GetUmbracoCacheItemAsync<T>(this IAppPolicyCache cache, string key, Func<Task<T>> query, int minutes = 60)
        {
            var item = cache.GetCacheItem<T>(UmbracoCacheKeyPrefix + key);

            if (item != null)
            {
                return item;
            }

            var result = await query();

            cache.AddToCache<T>(UmbracoCacheKeyPrefix + key, result, minutes);

            return result;
        }

        /// <summary>
        /// Removes an item from the Umbraco runtime cache
        /// </summary>
        /// <param name="cache">The cache</param>
        /// <param name="key">The key of the item</param>
        public static void RemoveFromUmbracoCache(this IAppPolicyCache cache, string key)
        {
            cache.ClearByKey(UmbracoCacheKeyPrefix + key);
        }

        /// <summary>
        /// Clears an item from the Umbraco runtime cache. It's an alias for Remove!
        /// </summary>
        /// <param name="cache">The cache</param>
        /// <param name="key">The key of the item</param>
        public static void ClearFromUmbracoCache(this IAppPolicyCache cache, string key)
        {
            RemoveFromUmbracoCache(cache, key);
        }

        /// <summary>
        /// Attempts to get a typed item from the Umbraco cache (as an out parameter)
        /// </summary>
        /// <typeparam name="T">The type of the item</typeparam>
        /// <param name="cache">The cache</param>
        /// <param name="key">The unique key</param>
        /// <param name="item">The item to be retrieved</param>
        /// <returns>True if the item is retrieved; otherwise false</returns>
        public static bool TryGetItemFromUmbracoCache<T>(this IAppCache cache, string key, [NotNullWhen(returnValue: true)] out T? item) where T : class
        {
            item = cache.GetCacheItem<T>(UmbracoCacheKeyPrefix + key);
            return item != null;
        }

        /// <summary>
        /// Attempts to get a typed item from the Umbraco cache (as an out parameter)
        /// </summary>
        /// <typeparam name="T">The type of the item</typeparam>
        /// <param name="cache">The cache</param>
        /// <param name="key">The unique key</param>
        /// <param name="item">The item to be retrieved</param>
        /// <returns>True if the item is retrieved; otherwise false</returns>
        public static bool TryGetItemFromCache<T>(this IAppCache cache, string key, [NotNullWhen(returnValue: true)] out T? item) where T : class
        {
            item = cache.GetCacheItem<T>(key);
            return item != null;
        }

        private static void ThrowIfKeyAndFuncAreNull<T>(string key, Func<T> query)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentOutOfRangeException(nameof(key), "The cache key cannot be null or empty");
            }

            if (query == null)
            {
                throw new ArgumentNullException(nameof(query), "The query to be executed cannot be null");
            }
        }
    }
}