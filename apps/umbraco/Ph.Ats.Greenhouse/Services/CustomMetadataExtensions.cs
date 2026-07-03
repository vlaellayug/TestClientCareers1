using Ph.Ats.Greenhouse.Models;

namespace Ph.Ats.Greenhouse.Services
{
    /// <summary>
    /// Allows you to get typed custom data from the lists of metdata attached to a Greenhouse job
    /// </summary>
    /// <remarks>
    /// Greenhouse stores different types of metadata in the <see cref="Metadata.Value"/> object identified by an ID (which changes per implementation so you will need to change these to match IDs in your feed)
    /// This requires custom implications for each type. 
    /// Add custom methods in Ph.Import.Ats.Greenhouse.GreenhouseMetadataExtensions to encapsulate these
    /// </remarks>
    public static class CustomMetadataExtensions
    {
        /// <summary>
        /// Retrieves the converted value of a specific metadata item from a collection.
        /// </summary>
        /// <typeparam name="T">The target type to which the metadata value should be converted.</typeparam>
        /// <param name="metadataList">The collection of <see cref="Metadata"/> objects to search within.</param>
        /// <param name="id">The unique identifier of the metadata item to retrieve.</param>
        /// <returns>The converted value of the metadata item if found and convertible to type T; otherwise, the default value for type T.</returns>
        public static T? GetMetadataValue<T>(this IEnumerable<Metadata> metadataList, long id)
        {
            // Find the first metadata item in the list that matches the provided ID.
            var metadata = metadataList.FirstOrDefault(x => x.Id == id);

            // Check if a metadata item with the specified ID was found.
            if (metadata != null)
            {
                // If found, attempt to convert its value to the specified generic type T.
                var converted = metadata.GetConvertedValue<T>();
                // Return the converted value. This could be null if the conversion fails or the value is inherently null.
                return converted;
            }

            // If no metadata item with the given ID was found, return the default value for the type T.
            // This ensures a predictable return value when the requested metadata is absent.
            return default;
        }

        /// <summary>
        /// Retrieves the string value of a specific metadata item from a collection.
        /// </summary>
        /// <param name="metadataList">The collection of <see cref="Metadata"/> objects to search within.</param>
        /// <param name="id">The unique identifier of the metadata item to retrieve.</param>
        /// <returns>
        /// The string representation of the metadata's value, with any occurrences of "Select an Option"
        /// (case-insensitive) removed. Returns an empty string if the metadata item is not found,
        /// its value is null, or the value cannot be converted to a string.
        /// </returns>
        public static string GetMetadataStringValue(this IEnumerable<Metadata> metadataList, long id)
        {
            // Find the first metadata item in the list that matches the provided ID.
            var metadata = metadataList.FirstOrDefault(x => x.Id == id);

            // Check if the metadata item was found and if its Value property is not null.
            if (metadata?.Value != null)
            {
                // Convert the metadata's value to a string.
                // If the conversion results in a non-null string, remove any occurrences of "Select an Option".
                string result = metadata.Value.ToString()?.Replace("Select an Option", string.Empty, StringComparison.OrdinalIgnoreCase) ?? string.Empty;
                return result;
            }

            // Return an empty string if the metadata item was not found or its value was null.
            return string.Empty;
        }

        /// <summary>
        /// Retrieves a boolean value from a collection of metadata items based on its ID.
        /// </summary>
        /// <param name="metadataList">The collection of metadata items to search within.</param>
        /// <param name="id">The unique identifier of the metadata item whose boolean value is to be retrieved.</param>
        /// <returns>
        /// The boolean value of the metadata item if it exists and can be parsed as a boolean.
        /// Returns <c>false</c> if the metadata item is not found, its string value is null or empty,
        /// or if the string value cannot be successfully parsed into a boolean.
        /// </returns>
        public static bool GetMetadataBoolValue(this IEnumerable<Metadata> metadataList, long id)
        {
            // First, attempt to retrieve the metadata value as a string.
            var value = metadataList.GetMetadataStringValue(id);

            // Attempt to parse the retrieved string value into a boolean.
            if (bool.TryParse(value, out var returnValue))
            {
                // If parsing is successful, return the parsed boolean value.
                return returnValue;
            }

            // If the metadata item was not found, its string value was null/empty,
            // or the string could not be parsed as a boolean, return false as a default.
            return false;
        }
    }
}
