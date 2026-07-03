using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Ph.BasePackage.Helpers;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extensions to IEnumerable
    /// </summary>
    public static class IEnumerableExtensions
    {
        /// <summary>
        /// Converts a string array to <see cref="StringValues"/> structure
        /// </summary>
        public static StringValues ToStringValues(this string[] source)
        {
            return new StringValues(source);
        }

        /// <summary>
        /// Converts an enumerable of string to <see cref="StringValues"/> structure
        /// </summary>
        public static StringValues ToStringValues(this IEnumerable<string> source)
        {
            return new StringValues(source.ToArray());
        }

        /// <summary>
        /// Gets a random element from a collection. If the collection is empty returns null.
        /// </summary>
        /// <typeparam name="T">The type of the element</typeparam>
        /// <param name="enumerable">The list of items</param>
        /// <returns>A random element from the list</returns>
        public static T? RandomElement<T>(this IEnumerable<T> enumerable) where T : notnull
        {
            return RandomElement(enumerable, Random.Shared);
        }

        /// <summary>
        /// Gets a random element from a collection using an existing seeded random. If the collection is empty returns null.
        /// </summary>
        /// <typeparam name="T">The type of the element</typeparam>
        /// <param name="enumerable">The list of items</param>
        /// <param name="rnd">The random generator</param>
        /// <returns>A random element from the list</returns>
        public static T? RandomElement<T>(this IEnumerable<T>? enumerable, Random rnd) where T : notnull
        {
            ArgumentNullException.ThrowIfNull(rnd);

            if (enumerable is null)
            {
                return default;
            }

            if (enumerable is IList<T> list)
            {
                int count = list.Count;
                return count == 0 ? default : list[rnd.Next(count)];
            }

            T? result = default;
            int countSeen = 0;

            foreach (var item in enumerable)
            {
                countSeen++;
                if (rnd.Next(countSeen) == 0)
                {
                    result = item;
                }
            }

            return result;
        }

        /// <summary>
        /// Returns up to the specified maximum number of randomly selected elements from the source sequence.
        /// </summary>
        /// <remarks>The returned elements are selected without replacement. The order of elements in the
        /// result is randomized. This method enumerates the source sequence only as much as necessary to select the
        /// requested number of elements.</remarks>
        /// <typeparam name="T">The type of elements in the source sequence.</typeparam>
        /// <param name="source">The sequence from which to select random elements. Cannot be null.</param>
        /// <param name="max">The maximum number of elements to return. Must be non-negative. If zero, an empty list is returned.</param>
        /// <param name="rnd">The random number generator to use for element selection. Cannot be null.</param>
        /// <returns>A list containing up to max randomly selected elements from the source sequence. If the source contains
        /// fewer elements than max, all elements are returned in random order. If the source is empty, an empty list is
        /// returned.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if max is negative.</exception>
        public static List<T> RandomElements<T>(this IEnumerable<T> source, int max, Random rnd)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(rnd);

            if (max < 0)
                throw new ArgumentOutOfRangeException(nameof(max), "max must be non-negative.");

            if (max == 0)
                return [];

            if (source is IReadOnlyList<T> readOnlyList)
            {
                int count = readOnlyList.Count;

                if (count == 0)
                    return [];

                if (max >= count)
                {
                    var allItems = new List<T>(count);
                    for (int i = 0; i < count; i++)
                    {
                        allItems.Add(readOnlyList[i]);
                    }

                    ShuffleInPlace(allItems, rnd);
                    return allItems;
                }

                var indices = new int[count];
                for (int i = 0; i < count; i++)
                {
                    indices[i] = i;
                }

                for (int i = 0; i < max; i++)
                {
                    int swapIndex = rnd.Next(i, count);
                    (indices[i], indices[swapIndex]) = (indices[swapIndex], indices[i]);
                }

                var selectedItems = new List<T>(max);
                for (int i = 0; i < max; i++)
                {
                    selectedItems.Add(readOnlyList[indices[i]]);
                }

                return selectedItems;
            }

            var reservoir = new List<T>(max);
            int seen = 0;

            foreach (var item in source)
            {
                if (seen < max)
                {
                    reservoir.Add(item);
                }
                else
                {
                    int j = rnd.Next(seen + 1);
                    if (j < max)
                    {
                        reservoir[j] = item;
                    }
                }

                seen++;
            }

            ShuffleInPlace(reservoir, rnd);
            return reservoir;
        }

        /// <summary>
        /// Gets a number of random elements from the list using <see cref="Random.Shared"/> as the seed
        /// </summary>
        /// <typeparam name="T">The type of the list</typeparam>
        /// <param name="source">The original source</param>
        /// <param name="max">The maximum items to return</param>
        /// <returns>Up to max random items from the source</returns>
        public static IEnumerable<T> RandomElements<T>(this IEnumerable<T> source, int max) => RandomElements(source, max, Random.Shared);

        /// <summary>
        /// Shuffles an enumerable in a random manner
        /// </summary>
        /// <typeparam name="T">The type of the list</typeparam>
        /// <param name="source">The original source</param>
        /// <param name="rnd">A random instance</param>
        /// <returns>A new list, randomised</returns>
        public static List<T> Shuffle<T>(this IEnumerable<T> source, Random rnd)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(rnd);

            List<T> elements = Enumerable.TryGetNonEnumeratedCount(source, out int count)
                ? new List<T>(count)
                : [];

            elements.AddRange(source);

            ShuffleInPlace(elements, rnd);

            return elements;
        }

        /// <summary>
        /// Shuffles an enumerable in a random manner using <see cref="Random.Shared"/> as the seed
        /// </summary>
        /// <typeparam name="T">The type of the list</typeparam>
        /// <param name="source">The original source</param>
        /// <returns>A new list, randomised</returns>
        public static List<T> Shuffle<T>(this IEnumerable<T> source) => Shuffle(source, Random.Shared);

        private static void ShuffleInPlace<T>(List<T> list, Random rnd)
        {
            for (int i = 0; i < list.Count - 1; i++)
            {
                int j = rnd.Next(i, list.Count);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        /// <summary>
        /// Takes the last N items from the end of a collection
        /// </summary>
        /// <typeparam name="T">The type of collection</typeparam>
        /// <param name="source">The source collection</param>
        /// <param name="amount">The amount to take</param>
        /// <returns>The last elements</returns>
        public static IEnumerable<T> TakeLast<T>(this IList<T> source, int amount)
        {
            if (source == null || amount < 1)
            {
                return [];
            }

            return source.Skip(Math.Max(0, source.Count - amount));
        }

        /// <summary>
        /// Takes the last N items from the end of a collection
        /// </summary>
        /// <typeparam name="T">The type of collection</typeparam>
        /// <param name="source">The source collection</param>
        /// <param name="amount">The amount to take</param>
        /// <returns>The last elements</returns>
        public static IEnumerable<T> TakeLast<T>(this IEnumerable<T> source, int amount)
        {
            if (source == null || amount < 1)
            {
                return [];
            }

            return source.Skip(Math.Max(0, source.Count() - amount));
        }

        /// <summary>
        /// Converts a query collection to a dictionary
        /// </summary>
        /// <param name="query">The query to convert</param>
        public static Dictionary<string, StringValues> ToDictionary(this IQueryCollection query)
        {
            return query.Keys.ToDictionary(static k => k, v => query[v]);
        }

        /// <summary>
        /// Gets the most frequently occuring words in a list
        /// </summary>
        /// <param name="words">The word list</param>
        /// <param name="maxItems">The max numer of top items to return</param>
        /// <param name="minWordLength">The minimum word length to consider</param>
        /// <param name="ignoreCase">Whether to be case-insensitive (default - this returns all words as lower case)</param>
        /// <param name="trimWhitespace">Whether to trim whitsepace from words (defualt is true)</param>
        /// <returns></returns>
        public static IEnumerable<string> GetMostFrequentWords(this IEnumerable<string> words, int maxItems, int minWordLength = 2, bool ignoreCase = true, bool trimWhitespace = true)
        {
            return StringHelper.MostFrequentWords(words, maxItems, minWordLength, ignoreCase, trimWhitespace);
        }

        /// <summary>
        /// Returns true if the text ends with any of the endings in the collection
        /// </summary>
        /// <param name="text">The text to check</param>
        /// <param name="endings">The endings to compare against</param>
        /// <param name="comparer">The comparison method</param>
        /// <returns>True if any match; otherwise false</returns>
        public static bool EndsWithAny(this string text, IEnumerable<string> endings, StringComparison comparer = StringComparison.CurrentCulture)
        {
            if (text == null)
            {
                return false;
            }

            foreach (string ending in endings)
            {
                if (text.EndsWith(ending, comparer))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns true if the text starts with any of the starts in the collection
        /// </summary>
        /// <param name="text">The text to check</param>
        /// <param name="starts">The start texts to check against</param>
        /// <param name="comparer">The comparison method</param>
        /// <returns>True if any match; otherwise false</returns>
        public static bool StartsWithAny(this string text, IEnumerable<string> starts, StringComparison comparer = StringComparison.CurrentCulture)
        {
            if (text == null)
            {
                return false;
            }

            foreach (string start in starts)
            {
                if (text.StartsWith(start, comparer))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Filters a collection of strings and returns only those that are not null or empty
        /// </summary>
        /// <param name="collection">The collection of strings</param>
        /// <returns>A collection of non empty strings</returns>
        /// <remarks>
        /// This has to iterate the entire list so only use when necessary
        /// </remarks>
        public static IEnumerable<string> WhereNotNullOrEmpty(this IEnumerable<string?> collection)
        {
            return collection.Where(static x => !string.IsNullOrEmpty(x)).Select(static x => x!);
        }

        /// <summary>
        /// Filters a collection of strings and returns only those that are not null or whitespace
        /// </summary>
        /// <param name="collection">The collection of strings</param>
        /// <returns>A collection of non empty strings</returns>
        /// <remarks>
        /// This has to iterate the entire list so only use when necessary
        /// </remarks>
        public static IEnumerable<string> WhereNotNullOrWhitespace(this IEnumerable<string?> collection)
        {
            return collection.Where(static x => !string.IsNullOrWhiteSpace(x)).Select(static x => x!);
        }

        /// <summary>
        /// Filters a collection of strings and returns only a distinct list of those that are not null or empty, ordered alphabetically
        /// </summary>
        /// <param name="collection">The collection of strings</param>
        /// <returns>A collection of non empty strings</returns>
        public static IEnumerable<string> OrderedDistinct(this IEnumerable<string?> collection)
        {
            return collection.Distinct().WhereNotNullOrEmpty().OrderBy(static x => x);
        }

        /// <summary>
        /// Takes a dictionary whose value is a hashset of strings and orders the hashset values alphabetically
        /// </summary>
        /// <param name="dict">The dictionary</param>
        /// <returns>A new dictionary with the string values ordered</returns>
        public static Dictionary<string, IOrderedEnumerable<string>> ToOrderedDictionary(this Dictionary<string, HashSet<string>> dict)
        {
            return dict.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.OrderBy(static x => x));
        }

        /// <summary>
        /// Orders a string->string dictionary by key (case-insensitive stable ordering),
        /// returning a new dictionary.
        /// </summary>
        public static Dictionary<string, string> ToOrderedDictionary(this Dictionary<string, string> dict)
        {
            return dict
                .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value, StringComparer.OrdinalIgnoreCase);
        }
    }
}