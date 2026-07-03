using System.Text.RegularExpressions;

namespace Ph.OpenAI.Services
{
    /// <summary>
    /// Normalizes generated captions before they are saved as alt text.
    /// </summary>
    public static partial class ImageCaptionSanitizer
    {
        private static readonly Regex MultiWhitespaceRegex = IMageSantitizerRegex();

        /// <summary>
        /// Cleans a generated caption and returns an empty string when it should be discarded.
        /// </summary>
        /// <param name="caption">The raw caption.</param>
        /// <returns>A cleaned caption, or an empty string.</returns>
        public static string Sanitize(string? caption)
        {
            if (string.IsNullOrWhiteSpace(caption))
            {
                return string.Empty;
            }

            string cleaned = MultiWhitespaceRegex.Replace(caption.Trim(), " ");
            cleaned = cleaned.Trim('"', '\'', ' ', '.', ',', ';', ':');

            if (string.IsNullOrWhiteSpace(cleaned))
            {
                return string.Empty;
            }

            if (cleaned.StartsWith("sorry", StringComparison.OrdinalIgnoreCase) ||
                cleaned.StartsWith("i can't", StringComparison.OrdinalIgnoreCase) ||
                cleaned.StartsWith("i cannot", StringComparison.OrdinalIgnoreCase) ||
                cleaned.StartsWith("unable to", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            return cleaned;
        }

        [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
        private static partial Regex IMageSantitizerRegex();
    }
}
