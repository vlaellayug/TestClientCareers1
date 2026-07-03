using System.Text.Json.Serialization;

namespace Ph.Cognition.Translation.Models
{
    /// <summary>
    /// Represents a translation request
    /// </summary>
    public sealed class TranslationRequest
    {
        /// <summary>
        /// Sets the text to be translated
        /// </summary>
        /// <param name="text">The text</param>
        public TranslationRequest(string text)
        {
            Text = text;
        }

        /// <summary>
        /// Get or set the text to be translated
        /// </summary>
        [JsonPropertyName("Text")]
        public string Text { get; set; }

        public override string ToString() => Text ?? "[Empty]";
    }
}
