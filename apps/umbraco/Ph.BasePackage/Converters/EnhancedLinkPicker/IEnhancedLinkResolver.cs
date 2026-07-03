using System.Collections.Generic;

namespace Ph.BasePackage.Converters.EnhancedLinkPicker
{
    /// <summary>
    /// Resolves the raw stored JSON of the Enhanced Link Picker editor into <see cref="EnhancedLink"/> items.
    /// </summary>
    public interface IEnhancedLinkResolver
    {
        /// <summary>
        /// Parses the stored JSON and resolves each entry into an <see cref="EnhancedLink"/>.
        /// </summary>
        /// <param name="source">The raw JSON array stored by the editor.</param>
        /// <param name="preview">Whether to resolve content in preview mode.</param>
        /// <returns>The resolved links; empty when the source is empty or invalid.</returns>
        IEnumerable<EnhancedLink> Resolve(string? source, bool preview);
    }
}
