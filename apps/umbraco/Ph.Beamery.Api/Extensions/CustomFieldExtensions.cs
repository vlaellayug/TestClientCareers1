using Ph.Beamery.Api.Models.Json;

namespace Ph.Beamery.Api.Extensions
{
    public static class CustomFieldExtensions
    {
        /// <summary>
        /// Checks if a given ID exists in a custom field using the field name.
        /// </summary>
        /// <param name="customFields">An array of custom fields to search.</param>
        /// <param name="name">The name of the custom field to match.</param>
        /// <param name="id">The ID to check for in the custom field options.</param>
        /// <returns>True if the ID exists using the specified field name, otherwise false.</returns>
        public static bool IsValueExistsByFieldName(this Customfield[]? customFields, string name, string id)
        {
            if (customFields == null) return false;

            return customFields.Any(field =>
             field.Name == name && (field.OptionIds?.Any(option => option.Id == id) ?? false));
        }

        /// <summary>
        /// Checks if a given ID exists in a custom field using the field ID.
        /// </summary>
        /// <param name="customFields">An array of custom fields to search.</param>
        /// <param name="fieldId">The ID of the custom field to match.</param>
        /// <param name="id">The ID to check for in the custom field options.</param>
        /// <returns>True if the ID exists using the specified field ID, otherwise false.</returns>
        public static bool IsValueExistsFieldId(this Customfield[]? customFields, string fieldId, string id)
        {
            if (customFields == null) return false;

            return customFields.Any(field =>
                field.Id == fieldId && (field.OptionIds?.Any(option => option.Id == id) ?? false));
        }
    }
}
