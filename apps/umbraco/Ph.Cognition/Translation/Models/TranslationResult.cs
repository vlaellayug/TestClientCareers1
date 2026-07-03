using System.Text.Json.Serialization;

namespace Ph.Cognition.Translation.Models
{
    /// <summary>
    /// The result(s) of a translation request
    /// </summary>
    public sealed class TranslationResult
    {
        /// <summary>
        /// Get the language that was detected. If you explicitly set the language in "from" this will be NULL.
        /// </summary>
        [JsonPropertyName("detectedLanguage")]
        public DetectedLanguage? DetectedLanguage { get; set; }

        /// <summary>
        /// Get the translation(s)
        /// </summary>
        [JsonPropertyName("translations")]
        public List<Translation> Translations { get; set; } = new List<Translation>();
    }
}
