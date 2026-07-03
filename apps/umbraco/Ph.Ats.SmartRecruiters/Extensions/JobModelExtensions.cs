using Ph.Ats.SmartRecruiters.Models.Json.JobsApi;
using Ph.Ats.SmartRecruiters.Models.Json.Posting;

namespace Ph.Ats.SmartRecruiters.Extensions
{
    /// <summary>
    /// SR job extensions for getting custom fields and labels
    /// </summary>
    public static class JobModelExtensions
    {
        public static string? GetCustomFieldValue(this List<CustomField> customFields, string label, string? fallback = null)
        {
            if (customFields == null)
            {
                return fallback;
            }

            var field = customFields.FirstOrDefault(x => x.FieldLabel.InvariantEquals(label));

            return field?.ValueLabel ?? fallback;
        }

        /// <summary>
        /// Gets a custom field property value label from it's corresponding label
        /// </summary>
        /// <param name="job">The job</param>
        /// <param name="label">The label to match</param>
        /// <param name="fallback">The optional fallback value if not found - defaults to null</param>
        /// <param name="startsWithMatch">Whether to match when only the start of the label matches (partial match)</param>
        /// <returns>The value or fallback if not found</returns>
        public static string? GetPropertyValueByLabel(this JobDetail job, string label, string? fallback = null, bool startsWithMatch = false)
        {
            if (job.Properties == null)
            {
                return fallback;
            }

            Property prop;

            if (startsWithMatch)
            {
                prop = job.Properties.FirstOrDefault(x => x.Label.InvariantStartsWith(label)) ?? new Property();
            }
            else
            {
                prop = job.Properties.FirstOrDefault(x => x.Label.InvariantEquals(label)) ?? new Property();
            }

            if (prop?.Value != null)
            {
                return prop.Value.Label;
            }

            return fallback;
        }
    }
}
