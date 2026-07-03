using Ph.ContentApi.Contracts.Models;

namespace Ph.Modules
{
    /// <summary>
    /// Interface for content models that have a bodyText property
    /// </summary>
    public interface IHasBodyText
    {
        /// <summary>
        /// Gets the main body rich-text content for this content
        /// </summary>
        RichTextValue? BodyText { get; }
    }
}
