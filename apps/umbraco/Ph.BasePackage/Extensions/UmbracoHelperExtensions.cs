using System.Globalization;
using Ph.BasePackage.Helpers;
using Umbraco.Cms.Web.Common;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extensions to the UmbracoHelper (eg. @Umbraco)
    /// </summary>
    public static class UmbracoHelperExtensions
    {
        /// <summary>
        /// Gets a value from the Umbraco dictionary
        /// </summary>
        /// <param name="helper">The Umbraco helper</param>
        /// <param name="key">The key in the dictionary</param>
        /// <param name="fallback">The optional fallback value - if left empty defaults to the key name</param>
        /// <param name="forceCulture">Used to force the dictionary to get a value back for a particular culture, ignoring the current culture</param>
        /// <returns>The value</returns>
        public static string Dictionary(this UmbracoHelper helper, string? key, string? fallback = null, CultureInfo? forceCulture = null)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            string value;

            if (forceCulture != null)
            {
                using (new TemporaryThreadCulture(forceCulture))
                {
                    value = helper.GetDictionaryValueOrDefault(key, fallback ?? $"[{key}]");
                }
            }
            else
            {
                value = helper.GetDictionaryValueOrDefault(key, fallback ?? $"[{key}]");
            }
            

            return value;
        }
    }
}