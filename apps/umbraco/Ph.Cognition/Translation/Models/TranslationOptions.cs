namespace Ph.Cognition.Translation.Models
{
    /// <summary>
    /// Optional parameters for a translation request
    /// </summary>
    /// <remarks>
    /// See https://docs.microsoft.com/en-us/azure/cognitive-services/translator/reference/v3-0-translate
    /// </remarks>
    public sealed class TranslationOptions
    {
        /// <summary>
        /// Specifies the language of the input text
        /// </summary>
        public string? From { get; set; }

        /// <summary>
        /// Specifies a fallback language if the language of the input text can't be identified. 
        /// Language autodetection is applied when the <see cref="From"/> parameter is omitted. 
        /// If detection fails, the <see cref="SuggestedFrom"/> language will be assumed.
        /// </summary>
        public string? SuggestedFrom { get; set; }

        /// <summary>
        /// Defines whether the text being translated is plain text or HTML text.
        /// Any HTML needs to be a well-formed, complete element.
        /// </summary>
        public TextType? TextType { get; set; }
    }
}
