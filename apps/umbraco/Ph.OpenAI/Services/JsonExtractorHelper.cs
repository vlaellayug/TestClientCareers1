using System.Text.RegularExpressions;

namespace Ph.OpenAI.Services
{
    /// <summary>
    /// Helper class to test for and extract JSON from a string
    /// </summary>
    public static partial class JsonExtractorHelper
    {
        /// <summary>
        /// Extracts JSON from a string that is surrounded by triple backticks (in a format opften used by OpenAI)
        /// </summary>
        /// <param name="input">The string input to extract from</param>
        /// <returns>The JSON string or null if not found</returns>
        public static string? ExtractDelimittedJson(string? input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return null;
            }

            // Regular expression to extract JSON surrounded by triple backticks

            var regex = DelimittedJsonRegex();
            var match = regex.Match(input);

            if (match.Success)
            {
                return match.Groups[1].Value;
            }

            return null; // Return null if no match is found
        }

        /// <summary>
        /// A helper method to determine if a string appears to contain JSON surrounded by triple backticks (in a format opften used by OpenAI)
        /// </summary>
        /// <param name="input">The string input to check</param>
        /// <returns>True if it does; otherwise false</returns>
        public static bool AppearsToContainJson(string? input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return false;
            }

            return input.Contains("```json", StringComparison.OrdinalIgnoreCase);
        }

        [GeneratedRegex(@"```json\s*(\{.*\})\s*```", RegexOptions.Singleline | RegexOptions.IgnorePatternWhitespace | RegexOptions.IgnoreCase)]
        private static partial Regex DelimittedJsonRegex();
    }
}
