namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Configuration for displaying a single field
    /// </summary>
    public class FieldDisplayConfig
    {
        /// <summary>
        /// Field name (case-insensitive, matches JobResult property or AzureJobResult property)
        /// Examples: "teams", "locations", "workPattern", "salaryRange"
        /// </summary>
        public string Field { get; set; } = string.Empty;

        /// <summary>
        /// Icon identifier for the field (frontend determines the actual icon)
        /// Use constants from FrontendIcons class for valid icon names.
        /// Examples: FrontendIcons.Briefcase, FrontendIcons.MapPin, FrontendIcons.Clock
        /// See Ph.Modules.ContentApi.Controllers.JobBoard.Constants.FrontendIcons for all available icons.
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Optional custom label (if null, frontend uses default label)
        /// </summary>
        public string? Label { get; set; }

        /// <summary>
        /// Format type indicating what kind of value the frontend should expect
        /// String: Already formatted by backend (teams, locations, etc.)
        /// Date: ISO date string that frontend should format with timezone/locale
        /// Boolean: True/false value
        /// </summary>
        public FieldDisplayFormat Format { get; set; } = FieldDisplayFormat.String;
    }
}
