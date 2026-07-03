using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Ph.BasePackage.Models;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extending the TempData dictionary
    /// </summary>
    public static class TempDataExtensions
    {
        private const string AlertKeyPrefix = "AlertModel::";

        /// <summary>
        /// Gets whether there are any values in TempData that are Alerts
        /// </summary>
        /// <param name="tempdata">The TempData dictionary</param>
        /// <returns>True if any values are alerts; otherwise false</returns>
        public static bool ContainsAlerts(this ITempDataDictionary tempdata)
        {
            return tempdata.Keys.Any(k => k.StartsWith(AlertKeyPrefix));
        }

        /// <summary>
        /// Adds an alert model to tempdata
        /// </summary>
        /// <param name="tempdata">Tempdata</param>
        /// <param name="alert">The alert model</param>
        /// <returns>
        /// The randomly generated key
        /// </returns>
        public static string? AddAlert(this ITempDataDictionary tempdata, AlertModel alert)
        {
            if (tempdata != null && alert != null)
            {
                string key = AlertKeyPrefix + Path.GetRandomFileName();
                tempdata.Put(key, alert);
                return key;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Adds an object to TempData by serialising it as JSON
        /// </summary>
        /// <typeparam name="T">The type of the object being added</typeparam>
        /// <param name="tempData">The TempData dictionary</param>
        /// <param name="key">The name of the key</param>
        /// <param name="value">The value to be stored</param>
        public static void Put<T>(this ITempDataDictionary tempData, string key, T value) where T : class
        {
            tempData[key] = JsonSerializer.Serialize(value);
        }

        /// <summary>
        /// Attempts to get an object from TempData
        /// </summary>
        /// <typeparam name="T">The type of the object being retrieved</typeparam>
        /// <param name="tempData">The TempData dictionary</param>
        /// <param name="key">The name of the key</param>
        /// <returns>The object or null if not found</returns>
        public static T? Get<T>(this ITempDataDictionary tempData, string key) where T : class
        {
            tempData.TryGetValue(key, out var o);
            return o == null ? null : JsonSerializer.Deserialize<T>((string)o);
        }

        /// <summary>
        /// Gets an object from TempData without removing it
        /// </summary>
        /// <typeparam name="T">The type of the object being retrieved</typeparam>
        /// <param name="tempData">The TempData dictionary</param>
        /// <param name="key">The name of the key</param>
        /// <returns>The object or null if not found</returns>
        public static T? Peek<T>(this ITempDataDictionary tempData, string key) where T : class
        {
            var o = tempData.Peek(key);
            return o == null ? null : JsonSerializer.Deserialize<T>((string)o);
        }
    }
}
