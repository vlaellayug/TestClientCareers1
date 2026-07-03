using Microsoft.Extensions.Primitives;
using Ph.BasePackage.Helpers;
using System.Collections.Concurrent;

namespace Ph.BasePackage.Extensions
{
    public static class DictionaryExtensions
    {
        /// <summary>
        /// Converts a collection to a thread-safe Concurrent Dictionary
        /// </summary>
        /// <typeparam name="TKey">The key</typeparam>
        /// <typeparam name="TValue">The value</typeparam>
        /// <param name="source">The source collection</param>
        /// <returns>A Concurrent Dicitionary</returns>
        public static ConcurrentDictionary<TKey, TValue> ToConcurrentDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source) where TKey : notnull
        {
            if (source == null)
            {
                return new ConcurrentDictionary<TKey, TValue>();
            }

            return new ConcurrentDictionary<TKey, TValue>(source);
        }

        public static ConcurrentDictionary<TKey, TValue> ToConcurrentDictionary<TKey, TValue>(this IEnumerable<TValue> source, Func<TValue, TKey> keySelector) where TKey : notnull
        {
            if (source == null)
            {
                return new ConcurrentDictionary<TKey, TValue>();
            }

            return new ConcurrentDictionary<TKey, TValue>(
                from v in source
                select new KeyValuePair<TKey, TValue>(keySelector(v), v));
        }

        public static ConcurrentDictionary<TKey, TElement> ToConcurrentDictionary<TKey, TValue, TElement>(this IEnumerable<TValue> source, Func<TValue, TKey> keySelector, Func<TValue, TElement> elementSelector) where TKey : notnull, IEquatable<TKey>
        {
            if (source == null)
            {
                return new ConcurrentDictionary<TKey, TElement>();
            }

            return new ConcurrentDictionary<TKey, TElement>(
                from v in source
                select new KeyValuePair<TKey, TElement>(keySelector(v), elementSelector(v)));
        }

        /// <summary>
        /// Converts a dictionary of string values to a querystring
        /// </summary>
        /// <param name="dict">The dictionary</param>
        /// <param name="removeEmpty">Whether to remove empty</param>
        /// <returns>A query string</returns>
        public static string ToQueryString(this Dictionary<string, StringValues> dict, bool removeEmpty = false)
        {
            return QueryStringHelper.ToQueryString(dict, removeEmpty);
        }
    }

}
