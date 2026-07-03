using System.Text.Json.Serialization;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Represents the type of UI control for a filter field
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FilterFieldType
    {
        /// <summary>
        /// Single-line text input
        /// </summary>
        Textbox,

        /// <summary>
        /// Single-select dropdown
        /// </summary>
        Dropdown,

        /// <summary>
        /// Multi-select dropdown
        /// </summary>
        DropdownMulti,

        /// <summary>
        /// Single checkbox (for boolean fields)
        /// </summary>
        Checkbox,

        /// <summary>
        /// Multiple checkboxes
        /// </summary>
        CheckboxGroup,

        /// <summary>
        /// Radio buttons (single select)
        /// </summary>
        Radio,

        /// <summary>
        /// Numeric range input (slider)
        /// </summary>
        Range,

        /// <summary>
        /// Grouped geolocation fields (location textbox + lat/lng + radius slider)
        /// </summary>
        GeoLocation
    }
}
