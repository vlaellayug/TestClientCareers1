using System.Text.RegularExpressions;

namespace Ph.Import.Tests.HtmlCleaner
{
    public static partial class Helper
    {
        /// <summary>
        /// Strips whitespace (newlines, tabs, multiple spaces) to a single space.
        /// </summary>
        /// <param name="html"></param>
        /// <returns></returns>
        public static string Normalize(string html)
        {
            if (string.IsNullOrEmpty(html)) return string.Empty;
            return NormalizeRegex().Replace(html, " ").Trim();
        }

        [GeneratedRegex(@"\s+")]
        private static partial Regex NormalizeRegex();
    }
}
