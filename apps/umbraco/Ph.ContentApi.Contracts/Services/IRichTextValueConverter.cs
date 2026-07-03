using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Contracts.Services
{
    /// <summary>
    /// Converts rich text properties to RichTextValue objects with embedded blocks.
    /// </summary>
    public interface IRichTextValueConverter
    {
        /// <summary>
        /// Asynchronously converts a rich text property to a RichTextValue.
        /// </summary>
        /// <param name="property">The published property to convert.</param>
        /// <param name="culture">Optional culture variation.</param>
        /// <param name="segment">Optional segment variation.</param>
        /// <returns>A RichTextValue with markup and blocks, or null if conversion fails.</returns>
        Task<RichTextValue?> ConvertToRichTextValueAsync(IPublishedProperty property, string? culture = null, string? segment = null);
    }
}
