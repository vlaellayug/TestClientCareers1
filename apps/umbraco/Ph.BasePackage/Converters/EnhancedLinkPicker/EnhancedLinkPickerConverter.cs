using System;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;

namespace Ph.BasePackage.Converters.EnhancedLinkPicker
{
    /// <summary>
    /// Property value converter for the <c>Ph.EnhancedLinkPicker</c> editor.
    /// Produces a single <see cref="EnhancedLink"/> when the data type's maximum number
    /// of links is 1, otherwise <see cref="IEnumerable{EnhancedLink}"/> — mirroring the
    /// single/collection behaviour of Umbraco's Multi Url Picker.
    /// </summary>
    public sealed class EnhancedLinkPickerConverter : IPropertyValueConverter
    {
        /// <summary>The property editor alias this converter handles.</summary>
        public const string EditorAlias = "Ph.EnhancedLinkPicker";

        private readonly IEnhancedLinkResolver _resolver;

        /// <summary>Initializes a new instance of the <see cref="EnhancedLinkPickerConverter"/> class.</summary>
        public EnhancedLinkPickerConverter(IEnhancedLinkResolver resolver)
        {
            _resolver = resolver;
        }

        /// <inheritdoc />
        public bool IsConverter(IPublishedPropertyType propertyType) =>
            propertyType.EditorAlias.Equals(EditorAlias, StringComparison.Ordinal);

        /// <inheritdoc />
        public Type GetPropertyValueType(IPublishedPropertyType propertyType) =>
            IsSingle(propertyType) ? typeof(EnhancedLink) : typeof(IEnumerable<EnhancedLink>);

        /// <inheritdoc />
        /// <remarks>
        /// <see cref="PropertyCacheLevel.Snapshot"/> (matching Umbraco's MultiUrlPicker): the value
        /// is cached for the current published snapshot and re-resolved when a new snapshot is
        /// created (i.e. on publish), so renaming or moving the target node is reflected after it is
        /// published. Resolution lives in <see cref="ConvertIntermediateToObject"/> so this cache
        /// level actually applies (the intermediate value is always cached at Element level).
        /// </remarks>
        public PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType) =>
            PropertyCacheLevel.Snapshot;

        /// <inheritdoc />
        public bool? IsValue(object? value, PropertyValueLevel level)
        {
            var source = value?.ToString()?.Trim();
            return !string.IsNullOrEmpty(source) && source != "[]";
        }

        /// <inheritdoc />
        /// <remarks>
        /// Returns the raw stored JSON unchanged. Umbraco always caches the intermediate value at
        /// Element level regardless of <see cref="GetPropertyCacheLevel"/>, so the link resolution
        /// (which must reflect the target node's current name/url) is deferred to
        /// <see cref="ConvertIntermediateToObject"/>, which honours the configured cache level.
        /// </remarks>
        public object? ConvertSourceToIntermediate(IPublishedElement owner, IPublishedPropertyType propertyType, object? source, bool preview) =>
            source?.ToString();

        /// <inheritdoc />
        public object? ConvertIntermediateToObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview)
        {
            var links = _resolver.Resolve(inter as string, preview);
            return IsSingle(propertyType) ? links.FirstOrDefault() : links;
        }

        /// <inheritdoc />
        public object? ConvertIntermediateToXPath(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview) =>
            null;

        /// <summary>
        /// Returns true when the data type is configured to allow at most one link
        /// (<c>maxNumber == 1</c>), in which case the property exposes a single
        /// <see cref="EnhancedLink"/> rather than a collection.
        /// </summary>
        private bool IsSingle(IPublishedPropertyType propertyType) =>
            GetMaxNumber(propertyType) == 1;

        /// <summary>
        /// Reads the configured <c>maxNumber</c> from the strongly-typed data type configuration.
        /// Returns 0 (unlimited) when the data type has no configuration yet.
        /// </summary>
        private static int GetMaxNumber(IPublishedPropertyType propertyType) =>
            propertyType.DataType?.Configuration is EnhancedLinkPickerConfiguration config ? config.MaxNumber : 0;
    }
}
