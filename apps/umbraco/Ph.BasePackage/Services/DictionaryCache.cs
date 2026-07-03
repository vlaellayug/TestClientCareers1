using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// A simple cache using a thread-safe concurrent dictionary
    /// </summary>
    /// <typeparam name="TKey">The key type</typeparam>
    /// <typeparam name="TValue">The value type</typeparam>
    public class DictionaryCache<TKey, TValue> where TValue : class where TKey : notnull
    {
        private readonly ConcurrentDictionary<TKey, Lazy<TValue>> _cacheItemDictionary = new();

        /// <summary>
        /// Gets a value or, if not present, adds it by calling the delegate function
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="function">The function to call to get the value to add</param>
        /// <returns>The value</returns>
        public TValue GetOrAdd(TKey key, Func<TValue> function)
        {
            if (!_cacheItemDictionary.TryGetValue(key, out Lazy<TValue>? cacheItem))
            {
                cacheItem = new Lazy<TValue>(() => function(), LazyThreadSafetyMode.ExecutionAndPublication);

                if (!_cacheItemDictionary.TryAdd(key, cacheItem))
                {
                    cacheItem = _cacheItemDictionary[key];
                }
            }

            return cacheItem.Value;
        }

        /// <summary>
        /// Gets a value or, if not present, adds it by calling the delegate function asynchronously
        /// </summary>
        /// <param name="key">The key to add</param>
        /// <param name="function">a function that returns an async value</param>
        /// <returns>The value</returns>
        public async Task<TValue> GetOrAddAsync(TKey key, Func<Task<TValue>> function)
        {
            if (!_cacheItemDictionary.TryGetValue(key, out Lazy<TValue>? cacheItem))
            {
                var value = await function();

                cacheItem = new Lazy<TValue>(() => value, LazyThreadSafetyMode.ExecutionAndPublication);

                if (!_cacheItemDictionary.TryAdd(key, cacheItem))
                {
                    cacheItem = _cacheItemDictionary[key];
                }
            }

            return cacheItem.Value;
        }

        /// <summary>
        /// Tries to get the underlying value for a key
        /// </summary>
        /// <param name="key">The key being requested</param>
        /// <param name="value">The value, if present</param>
        /// <returns>True if the value retrieved; otherwise false</returns>
        public bool TryGetValue(TKey key, [NotNullWhen(returnValue: true)] out TValue? value)
        {
            if (_cacheItemDictionary.TryGetValue(key, out Lazy<TValue>? cacheItem))
            {
                value = cacheItem.Value;
                return true;
            }

            value = null;
            return false;
        }

        /// <summary>
        /// Tries to get the underlying lazy value for a key
        /// </summary>
        /// <param name="key">The key being requested</param>
        /// <param name="value">The lazy value, if present</param>
        /// <returns>True if the value retrieved; otherwise false</returns>
        public bool TryGetLazyValue(TKey key, [NotNullWhen(returnValue: true)] out Lazy<TValue>? value)
        {
            if (_cacheItemDictionary.TryGetValue(key, out Lazy<TValue>? cacheItem))
            {
                value = cacheItem;
                return true;
            }

            value = null;
            return false;
        }

        /// <summary>
        /// Gets the enumerator
        /// </summary>
        /// <returns>A dictionary enumrator</returns>
        public IEnumerator<KeyValuePair<TKey, Lazy<TValue>>> GetEnumerator() => _cacheItemDictionary.GetEnumerator();

        /// <summary>
        /// Gets the cache keys
        /// </summary>
        public IEnumerable<TKey> Keys => _cacheItemDictionary.Keys;

        /// <summary>
        /// Clears the cache
        /// </summary>
        public void Clear() => _cacheItemDictionary.Clear();

        /// <summary>
        /// Gets whether it contains the key
        /// </summary>
        /// <param name="key">The key</param>
        public bool ContainsKey(TKey key) => _cacheItemDictionary.ContainsKey(key);
    }
}
