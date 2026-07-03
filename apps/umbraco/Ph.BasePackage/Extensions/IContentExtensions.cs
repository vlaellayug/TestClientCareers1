using Umbraco.Cms.Core.Models;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extensions for non-published content
    /// </summary>
	public static class IContentExtensions
    {
        /// <summary>
        /// Gets the property as a boolean
        /// </summary>
        /// <param name="content">The IContent</param>
        /// <param name="alias">The property alias</param>
        /// <param name="defaultValue">The default value if this can't be parsed</param>
        /// <returns>A boolean</returns>
        public static bool GetBoolean(this IContent content, string alias, bool defaultValue = default)
        {
            if (!content.HasProperty(alias))
            {
                return defaultValue;
            }

            string value = content.GetValue(alias)?.ToString() ?? string.Empty;

            return value == "1" || value.InvariantEquals("true");
        }

        /// <summary>
        /// Gets the property as an integer
        /// </summary>
        /// <param name="content">The IContent</param>
        /// <param name="alias">The property alias</param>
        /// <param name="defaultValue">The default value if this can't be parsed</param>
        /// <returns>An Int32</returns>
        public static int GetInt(this IContent content, string alias, int defaultValue = default)
        {
            if (!content.HasProperty(alias))
            {
                return defaultValue;
            }

            string value = content.GetValue(alias)?.ToString() ?? string.Empty;

            if (int.TryParse(value, out int integer))
            {
                return integer;
            }

            return defaultValue;
        }

        /// <summary>
        /// Gets the property as a DateTime
        /// </summary>
        /// <param name="content">The IContent</param>
        /// <param name="alias">The property alias</param>
        /// <param name="defaultDate">The default date if this can't be parsed</param>
        /// <returns>A DateTime</returns>
        public static DateTime GetDateTime(this IContent content, string alias, DateTime defaultDate)
        {
            var obj = content.GetValue(alias);

            if (obj == null)
            {
                return defaultDate;
            }

            if (DateTime.TryParse(obj.ToString(), out DateTime parsed))
            {
                return parsed;
            }
            else
            {
                return parsed;
            }
        }
    }
}