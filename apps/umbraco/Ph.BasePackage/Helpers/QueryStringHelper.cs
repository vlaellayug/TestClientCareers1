using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Used to parse and manipulate an HTTP querystring [GET request]
    /// </summary>
    public class QueryStringHelper
    {
        /// <summary>
        /// Gets a reference to the underlying dictionary of querystring keys and values
        /// </summary>
        public Dictionary<string, StringValues> QueryStringDictionary { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryStringHelper"/> class using the passed querystring
        /// </summary>
        /// <param name="qs">The querystring to use</param>
        public QueryStringHelper(string? qs)
        {
            if (string.IsNullOrEmpty(qs))
            {
                this.QueryStringDictionary = [];
            }
            else
            {
                this.QueryStringDictionary = QueryHelpers.ParseQuery(qs);
            }
        }

        public QueryStringHelper(Dictionary<string, StringValues> keyValues)
        {
            this.QueryStringDictionary = keyValues ?? [];
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryStringHelper"/> class from an <see cref="HttpRequest"/>
        /// </summary>
        /// <param name="request">The HTTP request to use</param>
        public QueryStringHelper(HttpRequest request)
            : this((request ?? throw new ArgumentNullException(nameof(request))).Query)
        {
        }


        /// <summary>
        /// Initializes a new instance of the <see cref="QueryStringHelper"/> class from a <see cref="IQueryCollection"/>
        /// </summary>
        /// <param name="query">The querystring collection</param>
        public QueryStringHelper(IQueryCollection query)
        {
            this.QueryStringDictionary = query.ToDictionary(kv => kv.Key, kv => kv.Value);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryStringHelper"/> class from a <see cref="QueryString"/>
        /// </summary>
        /// <param name="queryString">The querystring</param>
        public QueryStringHelper(QueryString queryString) : this(queryString.Value)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryStringHelper"/> class from a <see cref="NameValueCollection"/>
        /// </summary>
        /// <param name="collection">The name value collection</param>
        public QueryStringHelper(NameValueCollection collection)
        {
            this.QueryStringDictionary = collection.AllKeys.ToDictionary(t => t ?? string.Empty, t => new StringValues(collection[t]));
        }

        /// <summary>
        /// Checks whether a key with the name exists
        /// </summary>
        /// <param name="name">The name to check</param>
        /// <returns>True if a key exists; otherwise false</returns>
        /// <remarks>If you need to check for a value use <see cref="HasValue(string)"/> instead</remarks>
        public bool Exists(string name)
        {
            return this.QueryStringDictionary.ContainsKey(name);
        }

        /// <summary>
        /// Checks whether a value (not null or empty) exists for the given key
        /// </summary>
        /// <param name="name">The name to check</param>
        /// <returns>True if it exists with a value; otherwise false</returns>
        public bool HasValue(string name)
        {
            return !string.IsNullOrEmpty(this.Value(name));
        }

        /// <summary>
        /// Removes any keys with empty values
        /// </summary>
        public void RemoveEmptyValues()
        {
            if (QueryStringDictionary.Count == 0)
            {
                return;
            }

            var keysToRemove = new List<string>();

            foreach (var item in QueryStringDictionary)
            {
                if (StringValues.IsNullOrEmpty(item.Value) || string.IsNullOrEmpty(item.Value.ToString()))
                {
                    keysToRemove.Add(item.Key);
                }
            }

            foreach (var key in keysToRemove)
            {
                QueryStringDictionary.Remove(key);
            }
        }

        /// <summary>
        /// Gets a string value by name and if it is null or empty returns a default value instead
        /// </summary>
        /// <param name="name">The value</param>
        /// <param name="defaultValue">The default value to return when null or empty</param>
        /// <returns>A value</returns>
        public string? Value(string name, string? defaultValue = default)
        {
            ArgumentNullException.ThrowIfNull(name);

            if (this.QueryStringDictionary.TryGetValue(name, out var value))
            {
                return value;
            }

            return defaultValue;
        }

        /// <summary>
        /// Gets a querystring value and converts it to the destination type. If it cannot be converted then the <paramref name="defaultValue"/> is returned instead. This will never return null.
        /// </summary>
        /// <typeparam name="T">The type to convert it to</typeparam>
        /// <param name="name">The name of the key to get</param>
        /// <param name="defaultValue">The optional default value to return if it cannot be converted. If left empty returns the default for the type.</param>
        /// <param name="formatProvider">The optional format provider eg. InvariantCulture</param>
        /// <returns>The value of the key converted to a type of T or the default value</returns>
        /// <remarks>If you want a nullable option see <see cref="NullableValue{T}(string, T?, IFormatProvider?)"/> method instead</remarks>
        public T Value<T>(string name, T defaultValue = default, IFormatProvider? formatProvider = null) where T : struct, IParsable<T>
        {
            var s = Value(name);

            if (string.IsNullOrWhiteSpace(s))
            {
                return defaultValue;
            }

            // Default to invariant if none provided
            var provider = formatProvider ?? CultureInfo.InvariantCulture;

            if (T.TryParse(s, provider, out var result))
            {
                return result;
            }

            return defaultValue;
        }

        /// <summary>
        /// Gets a querystring value and converts it to the destination type. If it cannot be converted then the <paramref name="defaultValue"/> is returned instead. Can return null.
        /// </summary>
        /// <typeparam name="T">The type to convert it to</typeparam>
        /// <param name="name">The name of the key to get</param>
        /// <param name="defaultValue">The optional default value to return if it cannot be converted. If left empty returns the default for the type (which can be null).</param>
        /// <param name="formatProvider">The optional format provider eg. InvariantCulture</param>
        /// <returns>The value of the key converted to a type of T or the default value</returns>
        /// <remarks>If you want a non-nullable option see <see cref="Value{T}(string, T?, IFormatProvider?)"/> method instead</remarks>
        public T? NullableValue<T>(string name, T? defaultValue = default, IFormatProvider? formatProvider = null) where T : struct, IParsable<T>
        {
            var s = Value(name);
            if (string.IsNullOrWhiteSpace(s))
            {
                return defaultValue;
            }

            if (T.TryParse(s, formatProvider, out var result))
            {
                return result;
            }

            return defaultValue;
        }

        /// <summary>
        /// Gets a querystring value and converts it to the destination type using the converter
        /// </summary>
        /// <typeparam name="T">The type to convert the value to</typeparam>
        /// <param name="name">The name of the key to get from the query string</param>
        /// <param name="converter">The delegate to perform the conversion</param>
        /// <param name="defaultValue">The default value to return when the converter fails or there is no value</param>
        /// <param name="throwOnError">Whether to throw an exception when there is an error converting (default = false)</param>
        /// <returns>The value of the key converted to a type of T</returns>
        public T? Value<T>(string name, Func<string?, T> converter, T? defaultValue = default, bool throwOnError = false)
        {
            if (converter == null)
            {
                throw new ArgumentNullException(nameof(converter), "The delegate converter cannot be null");
            }

            string? value = Value(name);

            if (string.IsNullOrEmpty(value))
            {
                return defaultValue;
            }

            try
            {
                return converter(value);
            }
            catch (Exception)
            {
                if (throwOnError)
                {
                    throw;
                }
                else
                {
                    return defaultValue;
                }
            }
        }

        /// <summary>
        /// Gets the named querystring value multiple times as a string collection
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>An enumerable (which will be empty if there are no matches)</returns>
        public IEnumerable<string> Values(string name, bool removeEmpty = true)
        {
            if (QueryStringDictionary.TryGetValue(name, out StringValues values))
            {
                return removeEmpty ? values.Where(x => !string.IsNullOrEmpty(x)).WhereNotNull() : values;
            }

            return [];
        }

        /// <summary>
        /// Gets multiple query string values for the given name (eg. ?cat=123&amp;cat=434&amp;cat=454)
        /// </summary>
        /// <typeparam name="T">The Type you want to convert the value to</typeparam>
        /// <param name="name">The name of the query string</param>
        /// <param name="defaultValue">A default value that is returned if it cannot be converted</param>
        /// <param name="formatProvider">The optional format provider eg. InvariantCulture</param>
        /// <returns>An enumerable of type T. If a value cannot be converted then default value is returned instead.</returns>
        public IEnumerable<T> Values<T>(string name, T defaultValue = default, IFormatProvider? formatProvider = null) where T : struct, IParsable<T>
        {
            if (!QueryStringDictionary.TryGetValue(name, out var values) || values.Count == 0)
            {
                return [];
            }

            var list = new List<T>(values.Count);

            foreach (var s in values)
            {
                if (string.IsNullOrWhiteSpace(s))
                {
                    continue;
                }

                if (T.TryParse(s, formatProvider, out var parsed))
                {
                    list.Add(parsed);
                }
                else
                {
                    list.Add(defaultValue);
                }
            }

            return list;
        }

        /// <summary>
        /// Gets multiple query string values for the given name (eg. ?cat=123&amp;cat=434&amp;cat=454)
        /// </summary>
        /// <typeparam name="T">The Type you want to convert the value to</typeparam>
        /// <param name="name">The name of the query string</param>
        /// <param name="converter">A delegate to perform the conversion</param>
        /// <param name="throwOnError">Whether to throw an exception when an error occurs during conversion</param>
        /// <returns>An enumerable of type T</returns>
        public IEnumerable<T> Values<T>(string name, Func<string?, T> converter, bool throwOnError = false)
        {
            ArgumentNullException.ThrowIfNull(converter);

            if (!QueryStringDictionary.TryGetValue(name, out var values) || values.Count == 0)
            {
                return [];
            }

            var list = new List<T>(values.Count);

            foreach (var value in values)
            {
                try
                {
                    list.Add(converter(value));
                }
                catch (Exception)
                {
                    if (throwOnError) throw;
                }
            }

            return list;
        }

        /// <summary>
        /// Adds a value to the querystring
        /// </summary>
        /// <param name="name">The name of the key</param>
        /// <param name="values">The values to add. This can be a string or a collection of strings.</param>
        public void Add(string name, StringValues values)
        {
            if (QueryStringDictionary.TryGetValue(name, out var existing))
            {
                QueryStringDictionary[name] = StringValues.Concat(existing, values);
            }
            else
            {
                QueryStringDictionary[name] = values;
            }
        }

        /// <summary>
        /// Adds the specified name and value (converted to a string) to the querystring. If the value is null an empty string is added. If the key alreadys exists, you will get multiple back.
        /// </summary>
        /// <param name="name">The name to add</param>
        /// <param name="value">The value to add</param>
        public void Add<T>(string name, T value) where T : struct
        {
            var val = value.ToString() ?? string.Empty;
            this.Add(name, val);
        }

        /// <summary>
        /// Adds the specified name and value (converted to a string) to the querystring. If the name key already exists it is replaced; otherwise it is added.
        /// </summary>
        /// <param name="name">The name to add</param>
        /// <param name="value">The value to add</param>
        public void AddOrReplace<T>(string name, T value) where T : struct
        {
            var val = value.ToString() ?? string.Empty;
            QueryStringDictionary[name] = new StringValues(val);
        }

        /// <summary>
        /// Adds an object that will be converted to it's string representation. If the key alreadys exists, you will get multiple back.
        /// </summary>
        /// <param name="name">The querystring key</param>
        /// <param name="value">The value to addd</param>
        public void Add(string name, object value)
        {
            var val = value.ToString();

            if (val != null)
            {
                this.Add(name, val);
            }
        }

        /// <summary>
        /// Adds the specified name and value (converted to a string) to the querystring. If the name key already exists it is replaced; otherwise it is added.
        /// </summary>
        /// <param name="name">The name to add</param>
        /// <param name="value">The value to add</param>
        public void AddOrReplace(string name, object value)
        {
            var val = value.ToString();

            if (val != null)
            {
                if (this.QueryStringDictionary.ContainsKey(name))
                {
                    this.Replace(name, val);
                }
                else
                {
                    this.Add(name, val);
                }
            }
        }

        /// <summary>
        /// Adds a collection of struct values of type T with the same key
        /// </summary>
        /// <typeparam name="T">The type of the collection (must be a struct)</typeparam>
        /// <param name="name">The querystring name key</param>
        /// <param name="values">The collection of values to add</param>
        public void AddMany<T>(string name, IEnumerable<T> values) where T : struct
        {
            foreach (var item in values ?? [])
            {
                this.Add(name, item);
            }
        }

        /// <summary>
        /// Replaces a value if a key with that value already exists. The value is converted to a string. Does nothing if no matching key found.
        /// </summary>
        /// <param name="name">The name to add</param>
        /// <param name="value">The value to add</param>
        /// <returns>True if the item was replaced; otherwise false</returns>
        public bool Replace(string name, StringValues value)
        {
            if (this.QueryStringDictionary.ContainsKey(name))
            {
                this.QueryStringDictionary[name] = value;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Removes the key with the name
        /// </summary>
        /// <param name="name">The name of the key to remove</param>
        public void Remove(string name)
        {
            this.QueryStringDictionary.Remove(name);
        }

        /// <summary>
        /// Clears the querystring making it empty
        /// </summary>
        public void Clear()
        {
            this.QueryStringDictionary = [];
        }

        /// <summary>
        /// Returns a count of the keys in the querystring
        /// </summary>
        /// <returns>A positive integer or 0 if no values</returns>
        public int Count()
        {
            return this.QueryStringDictionary.Count;
        }

        /// <summary>
        /// Returns a <see cref="T:System.String"/> that represents the current querystring. Starts with a ?
        /// </summary>
        /// <returns>
        /// A <see cref="T:System.String"/> that represents the current <see cref="T:System.Object"/>.
        /// </returns>
        public override string ToString() => ToQueryString(this.QueryStringDictionary);

        /// <summary>
        /// Returns a <see cref="T:System.String"/> that represents the current querystring. Starts with a ?. Has option to remove empty items.
        /// </summary>
        /// <param name="removeEmpty">Set to true to remove empty parameters</param>
        /// <returns></returns>
        public string ToString(bool removeEmpty) => ToQueryString(this.QueryStringDictionary, removeEmpty);

        /// <summary>
        /// Converts a dictionary of string values to a query string
        /// </summary>
        /// <param name="dict">The dictionary</param>
        /// <param name="keysToRemove">Keys to strip from the query string (even if they contain values)</param>
        /// <returns>A query string (which may be empty)</returns>
        public static string ToQueryString(IDictionary<string, StringValues> dict, bool removeEmpty = false, IEnumerable<string>? keysToRemove = null)
        {
            if (dict is null || dict.Count == 0)
            {
                return string.Empty;
            }

            // Copy so we don't mutate the caller's dictionary
            var copy = new Dictionary<string, StringValues>(dict, StringComparer.Ordinal);

            HashSet<string>? keysToRemoveSet = null;
            if (keysToRemove is not null)
            {
                keysToRemoveSet = keysToRemove is HashSet<string> hs
                    ? hs
                    : new HashSet<string>(keysToRemove, StringComparer.Ordinal);
            }

            if (removeEmpty || keysToRemoveSet is not null)
            {
                var removeList = new List<string>();

                foreach (var row in copy)
                {
                    if (removeEmpty)
                    {
                        if (row.Value == StringValues.Empty || string.IsNullOrEmpty(row.Value.ToString()))
                        {
                            removeList.Add(row.Key);
                            continue;
                        }
                    }

                    if (keysToRemoveSet is not null && keysToRemoveSet.Contains(row.Key))
                    {
                        removeList.Add(row.Key);
                    }
                }

                foreach (var key in removeList)
                {
                    copy.Remove(key);
                }
            }

            if (copy.Count == 0)
            {
                return string.Empty;
            }

            var qs = QueryString.Create(copy);
            return qs.Value ?? string.Empty;
        }

        public static T ConvertToObject<T>(IDictionary<string, StringValues> source) where T : class, new()
        {
            var someObject = new T();
            var someObjectType = someObject.GetType();

            foreach (var item in source)
            {
                var prop = someObjectType.GetProperty(item.Key, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

                if (prop != null)
                {
                    var genericType = prop.PropertyType.GetGenericArguments().FirstOrDefault();

                    if (genericType != null)
                    {
                        var listType = typeof(List<>).MakeGenericType(genericType);

                        if (listType != null)
                        {
                            if (Activator.CreateInstance(listType) is IList instance)
                            {
                                foreach (var stringVal in item.Value)
                                {
                                    try
                                    {
                                        var converted = Convert.ChangeType(stringVal?.ToString(), genericType);
                                        instance.Add(converted);
                                    }
                                    catch
                                    {
                                    }
                                }

                                prop.SetValue(someObject, instance, null);
                            }
                        }
                    }
                    else if (item.Value.Count == 1)
                    {
                        try
                        {
                            var converted = Convert.ChangeType(item.Value.ToString(), prop.PropertyType);
                            prop.SetValue(someObject, converted);
                        }
                        catch
                        {
                        }
                    }
                }
            }

            return someObject;
        }

        /// <summary>
        /// Returns the string representation of the querystring without the leading question mark (?)
        /// </summary>
        /// A <see cref="T:System.String"/> that represents the current <see cref="T:System.Object"/>.
        public string ToStringWithoutQuestionMark() => this.ToString().TrimStart('?');
    }
}