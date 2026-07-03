using System.Text.RegularExpressions;

namespace Ph.Ats.WorkdayDirect.Helpers
{
    internal static partial class ValidationHelper
    {
        private static readonly Regex WidRegex = WidVaidationRegex();

        /// <summary>
        /// Checks if the provided value looks like a Workday WID (a 32-character hexadecimal string). 
        /// This is a basic format check and does not guarantee that the WID is valid or exists in Workday.
        /// </summary>
        /// <param name="value">The value to check.</param>
        /// <returns>True if it is the correct format; otherwise false</returns>
        public static bool LooksLikeWorkdayWid(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            return WidRegex.IsMatch(value);
        }

        [GeneratedRegex("^[0-9A-Fa-f]{32}$", RegexOptions.Compiled)]
        private static partial Regex WidVaidationRegex();
    }
}
