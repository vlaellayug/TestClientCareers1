using System.Text.Json.Serialization;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Format types for field display
    /// Tells the frontend what type of value to expect and how to render it
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FieldDisplayFormat
    {
        /// <summary>
        /// Plain text string (default)
        /// Backend has already formatted arrays, locations, etc. into display strings
        /// Example: "Engineering, Technology" or "London, Greater London"
        /// </summary>
        String,

        /// <summary>
        /// Date/time value (ISO 8601 string)
        /// Frontend should format based on user timezone and locale
        /// Frontend can render as: relative time ("2 days ago"), short date ("Mar 15, 2024"), etc.
        /// </summary>
        Date,

        /// <summary>
        /// Boolean value (true/false)
        /// Frontend can render as Yes/No, checkmarks, icons, or switches
        /// </summary>
        Boolean,

        /// <summary>
        /// Image URL or logo identifier
        /// Frontend should render as an image (img tag, background image, etc.)
        /// Value is typically a URL or asset identifier
        /// </summary>
        Logo,

        /// <summary>
        /// Structured link object(s) with name and url properties
        /// Value can be a single SimpleLink or array of SimpleLink
        /// Frontend should render as clickable links
        /// Example: Team links, department links
        /// </summary>
        Link,

        /// <summary>
        /// Geographic location links with hierarchical structure (city, region, country)
        /// Value is an array of LocationLinkItem with nested city/region/country objects
        /// Each location has name and url properties for filtering
        /// Frontend should render as: "City, Region, Country / City, Region, Country"
        /// Example: "Puerto Vallarta, Jalisco, Mexico / Linares, Nuevo Leon, Mexico"
        /// </summary>
        LocationLink,

        /// <summary>
        /// Structured salary object (an <see cref="Ph.Jobs.Contracts.AzureJobSalary"/>) the frontend formats.
        /// Value carries the min/max/currency/period; the frontend composes the display string.
        /// </summary>
        Salary
    }
}
