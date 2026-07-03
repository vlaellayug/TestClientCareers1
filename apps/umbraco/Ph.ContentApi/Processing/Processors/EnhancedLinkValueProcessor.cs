using System.Reflection;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.ContentApi.Contracts.Models;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// Processes <see cref="EnhancedLink"/> values into <see cref="LinkItem"/> objects, copying the button type onto the item.
    /// </summary>
    public sealed class EnhancedLinkValueProcessor : BaseValueProcessor
    {
        private const string ButtonTypeFieldKey = "buttonType";

        /// <inheritdoc />
        protected override bool CanHandleSingleValue(object value, Type valueType) =>
            typeof(EnhancedLink).IsAssignableFrom(valueType);

        /// <inheritdoc />
        protected override Task<object?> ProcessSingleValueAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            if (value is EnhancedLink enhancedLink && enhancedLink.Link is not null)
            {
                LinkItem item = LinkItemMapper.Map(enhancedLink.Link);
                item.ButtonType = GetButtonType(enhancedLink);
                return Task.FromResult<object?>(item);
            }
            return Task.FromResult<object?>(null);
        }

        private static string? GetButtonType(EnhancedLink enhancedLink) =>
            enhancedLink.Fields is not null && enhancedLink.Fields.TryGetValue(ButtonTypeFieldKey, out var value)
                ? value?.ToString()
                : null;
    }
}
