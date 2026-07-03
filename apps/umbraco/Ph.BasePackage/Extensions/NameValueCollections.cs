using System.Collections.Specialized;
using System.Web;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extension methods for name value collections (eg. QueryString collections)
    /// </summary>
    public static class NameValueCollections
    {
        /// <summary>
        /// Returns a sanitised list of values from a query string
        /// </summary>
        /// <param name="value">The NameValuePair to clean</param>
        /// <param name="safeParameters">The safe parameters to included</param>
        /// <returns>A sanitised NameValuePair consisting of only the parameters supplied</returns>
        public static NameValueCollection Sanitise(this NameValueCollection value, params string[] safeParameters)
        {
            ArgumentNullException.ThrowIfNull(safeParameters);

            var sanitisedQueryStringCollection = new NameValueCollection();

            if (value != null)
            {
                foreach (string safeParameter in safeParameters)
                {
                    var param = value.Get(safeParameter);
                    if (param != null)
                    {
                        sanitisedQueryStringCollection.Add(safeParameter, param);
                    }
                }
            }

            return sanitisedQueryStringCollection;
        }

        /// <summary>
        /// Converts a NameValueCollection to a Dictionary of strings
        /// </summary>
        /// <param name="col">The collection to convert</param>
        /// <returns>A dictionary</returns>
        public static Dictionary<string, string> ToDictionary(this NameValueCollection col)
        {
            var dict = new Dictionary<string, string>(col.Count);

            foreach (var k in col.AllKeys)
            {
                if (k != null)
                {
                    dict.Add(k, col[k] ?? string.Empty);
                }
            }

            return dict;
        }

        /// <summary>
        /// Converts a NameValueCollection to a "query string" eg. x=1212&amp;y=something
        /// </summary>
        /// <param name="col">The collection</param>
        /// <param name="removeEmpty">When true strips out empty parameters with no value</param>
        /// <returns>A formatted "query string"</returns>
        public static string ToQueryString(this NameValueCollection col, bool removeEmpty = false)
        {
            if (col == null)
            {
                return string.Empty;
            }

            return string.Join("&", col.AllKeys.SelectMany(key => ((removeEmpty ? col.GetValues(key)?.Where(static x => !string.IsNullOrEmpty(x)) : col.GetValues(key)) ?? []).Select(val => string.Concat(HttpUtility.UrlEncode(key), "=", HttpUtility.UrlEncode(val)))));
        }

        /// <summary>
        /// Tries to get a value from a name value collection as an output parameter
        /// </summary>
        /// <param name="col">The collection</param>
        /// <param name="key">The key to check</param>
        /// <param name="value">The value returned by the key or null if not found</param>
        /// <returns>True if the key found; otherwise false</returns>
        public static bool TryGetValue(this NameValueCollection col, string key, out string? value)
        {
            value = null;

            if (col == null || !col.HasKeys())
            {
                return false;
            }

            value = col.Get(key);

            if (!string.IsNullOrEmpty(value))
            {
                return true;
            }

            return false;
        }
    }
}