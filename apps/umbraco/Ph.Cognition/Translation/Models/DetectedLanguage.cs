using System.Text.Json.Serialization;

namespace Ph.Cognition.Translation.Models
{
    /// <summary>
    /// Represents the language detected
    /// </summary>
    public sealed class DetectedLanguage
    {
        /// <summary>
        /// The language code
        /// </summary>
        [JsonPropertyName("language")]
        public string Language { get; set; } = string.Empty;

        /// <summary>
        /// The confidence score regarding the language
        /// </summary>
        [JsonPropertyName("score")]
        public double Score { get; set; }

        public override string ToString() => $"{Language} ({Score} confidence)";
    }
}
