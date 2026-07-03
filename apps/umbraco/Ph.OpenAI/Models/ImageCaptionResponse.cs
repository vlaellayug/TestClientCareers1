using System.Diagnostics.CodeAnalysis;

namespace Ph.OpenAI.Models
{
    /// <summary>
    /// Represents the result of generating an image caption.
    /// </summary>
    public sealed class ImageCaptionResponse
    {
        /// <summary>
        /// Gets or sets the generated caption.
        /// </summary>
        public string? Caption { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether caption generation succeeded.
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Caption))]
        public bool Success { get; set; }
    }
}
