using System.Text.Json.Serialization;

namespace Ph.Cognition.Translation.Models
{
    /// <summary>
    /// Represents a translated item
    /// </summary>
    public sealed class Translation
    {
        /// <summary>
        /// Get the translated text
        /// </summary>
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Get the language translated to
        /// </summary>
        [JsonPropertyName("to")]
        public string To { get; set; } = string.Empty;

        public override string ToString() => $"{To}: '{Text}'";
    }
}
