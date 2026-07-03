using System.Text.RegularExpressions;
using NUglify.Html;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Helper for working with Azure documents
    /// </summary>
    public static partial class AzureDocumentHelper
    {
        private static readonly Regex validKeyCharsRegex = CheckValidAzureKeyRegex();

        /// <summary>
        /// Strips invalid chars from a string to ensure it's a valid Azure search document Key
        /// Also makes lower case so works with URL provider.
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>A fixed key</returns>
        /// <remarks>
        /// Keys can only contain letters, digits, underscore (_), dash (-), or equal sign (=)
        /// </remarks>
        public static string EnsureValidAzureKey(string key)
        {
            return validKeyCharsRegex.Replace(key, string.Empty).Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Test if the "key" used for an Azure Document is valid - Keys can only contain letters, digits, underscore (_), dash (-), or equal sign (=)
        /// We also limit this to 64 as this seems reasonable, but in practice they can be up to 1024 if needed.
        /// </summary>
        /// <param name="key">The key to test</param>
        /// <returns>True if valid; otherwise false</returns>
        public static bool IsValidAzureKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key) || key.Length is < 2 or > 64)
            {
                return false;
            }

            foreach (char c in key)
            {
                bool isValid =
                    (c >= 'a' && c <= 'z') ||
                    (c >= 'A' && c <= 'Z') ||
                    (c >= '0' && c <= '9') ||
                    c == '-' || c == '_' || c == '=';

                if (!isValid)
                {
                    return false;
                }
            }

            return true;
        }

        [GeneratedRegex("[^a-zA-Z0-9-_=]", RegexOptions.Compiled)]
        private static partial Regex CheckValidAzureKeyRegex();
    }
}
