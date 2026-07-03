using Microsoft.Extensions.DependencyInjection;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Contracts.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using static Umbraco.Cms.Core.PropertyEditors.ValueConverters.ColorPickerValueConverter;

namespace Ph.ContentApi.Contracts.Extensions
{
    /// <summary>
    /// Extension methods for IPublishedContent and IPublishedElement
    /// </summary>
    public static class PublishedContentExtensions
    {
        /// <summary>
        /// Gets a RichTextValue from a property, including markup and embedded blocks.
        /// </summary>
        /// <param name="element">The published element</param>
        /// <param name="alias">The property alias</param>
        /// <param name="culture">Optional culture</param>
        /// <param name="segment">Optional segment</param>
        /// <returns>RichTextValue or null if property doesn't exist or has no value</returns>
        /// <remarks>
        /// This method blocks on async operations for compatibility with property getters.
        /// Use <see cref="GetRichTextAsync"/> in async contexts where possible.
        /// </remarks>
        public static RichTextValue? GetRichText(this IPublishedElement element, string alias, string? culture = null, string? segment = null)
        {
            return GetRichTextAsync(element, alias, culture, segment).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Asynchronously gets a RichTextValue from a property, including markup and embedded blocks
        /// </summary>
        /// <param name="element">The published element</param>
        /// <param name="alias">The property alias</param>
        /// <param name="culture">Optional culture</param>
        /// <param name="segment">Optional segment</param>
        /// <returns>RichTextValue or null if property doesn't exist or has no value</returns>
        public static async Task<RichTextValue?> GetRichTextAsync(this IPublishedElement element, string alias, string? culture = null, string? segment = null)
        {
            var property = element.GetProperty(alias);
            if (property == null)
                return null;

            var converter = StaticServiceProvider.Instance.GetRequiredService<IRichTextValueConverter>();
            return await converter.ConvertToRichTextValueAsync(property, culture, segment);
        }

        /// <summary>
        /// Checks if a RichTextItem has content (not null and has markup)
        /// </summary>
        /// <param name="richText">The RichTextItem to check</param>
        /// <returns>True if the model has content</returns>
        public static bool HasContent(this RichTextValue? richText)
        {
            return richText != null && !string.IsNullOrEmpty(richText.Markup);
        }

        /// <summary>
        /// Gets an ApiContentSummary from a property using the property alias
        /// </summary>
        /// <param name="content">The published content</param>
        /// <param name="alias">The property alias</param>
        /// <returns>ApiContentSummary or null if property doesn't exist or has no value</returns>
        public static ApiContentSummary? GetApiContentSummary(this IPublishedContent content, string alias)
        {
            var publishedContent = content.Value<IPublishedContent>(alias);
            return publishedContent != null ? new ApiContentSummary(publishedContent) : null;
        }

        /// <summary>
        /// Gets an IEnumerable of ApiContentSummary from a property using the property alias
        /// </summary>
        /// <param name="content">The published content</param>
        /// <param name="alias">The property alias</param>
        /// <returns>IEnumerable of ApiContentSummary</returns>
        public static IEnumerable<ApiContentSummary> GetApiContentSummaries(this IPublishedContent content, string alias)
        {
            var publishedContents = content.Value<IEnumerable<IPublishedContent>>(alias);
            return publishedContents?.Select(c => new ApiContentSummary(c)) ?? [];
        }

        /// <summary>
        /// Gets the color picker label value from a property, with optional fallback
        /// </summary>
        /// <param name="element">The published element</param>
        /// <param name="alias">The property alias</param>
        /// <param name="defaultValue">Default value if property is null or empty (default: "black")</param>
        /// <param name="toLowerCase">Whether to convert the label to lowercase (default: true)</param>
        /// <returns>The color label as a string</returns>
        public static string GetColorLabel(this IPublishedElement element, string alias, string defaultValue = "black", bool toLowerCase = true)
        {
            var pickedColor = element.Value<PickedColor>(alias);
            if (pickedColor?.Label == null)
                return defaultValue;

            return toLowerCase ? pickedColor.Label.ToLower() : pickedColor.Label;
        }
    }
}
