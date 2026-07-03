using System.Diagnostics.CodeAnalysis;

namespace Ph.Ats.WorkdayDirect.Soap.Models.Common
{
    public static class IDExtensions
    {
        /// <summary>
        /// Attempts to get the value of a specific ID type from a list of IDs.
        /// </summary>
        /// <param name="ids">The list of ids</param>
        /// <param name="typeName">The type name</param>
        /// <param name="value">The value if found</param>
        /// <returns>True if found; otherwise false</returns>
        public static bool TryGetValue(this List<ID> ids, string typeName, [NotNullWhen(returnValue: true)] out string? value)
        {
            value = null;

            if (ids == null)
            {
                return false;
            }

            value = ids.Where(id => id.Type.Equals(typeName, StringComparison.OrdinalIgnoreCase)).Select(id => id.Text).FirstOrDefault();

            return value != null;
        }

        /// <summary>
        /// Attempts to retrieve the value associated with the "WID" identifier from the list of IDs.
        /// </summary>
        /// <param name="ids">The list of ids</param>
        /// <param name="value">The value if found</param>
        /// <returns>True if found; otherwise false</returns>
        public static bool TryGetWid(this List<ID> ids, [NotNullWhen(returnValue: true)] out string? value)
        {
            return ids.TryGetValue("WID", out value);
        }

        public static string GetWid(this List<ID> ids, string defaultValue = "")
        {
            return ids.TryGetWid(out string? value) ? value : defaultValue;
        }

        public static string GetValueOrDefault(this List<ID> ids, string typeName, string defaultValue = "")
        {
            return ids.TryGetValue(typeName, out string? value) ? value : defaultValue;
        }

        public static string? GetValue(this List<ID> ids, string typeName)
        {
            return ids.TryGetValue(typeName, out string? value) ? value : null;
        }

        public static string GetValueOrWid(this List<ID> ids, string typeName)
        {
            return ids.GetValueOrDefault(typeName, ids.GetValueOrDefault("WID", string.Empty));
        }
    }
}
