using Ph.JobsBoard.Api.Models;

namespace Ph.JobsBoard.Api.Configuration
{
    /// <summary>
    /// Configuration metadata for a filter field
    /// Used to define filter field properties in FilterFieldConfiguration
    /// </summary>
    public class FilterFieldMetadata
    {
        /// <summary>
        /// Gets the URL parameter alias
        /// </summary>
        public string Alias { get; }

        /// <summary>
        /// Gets the display label
        /// </summary>
        public string Label { get; }

        /// <summary>
        /// Gets the field type
        /// </summary>
        public FilterFieldType FieldType { get; }

        /// <summary>
        /// Gets or sets the alias of the parent filter this depends on
        /// </summary>
        public string? DependsOn { get; set; }

        /// <summary>
        /// Gets or sets which mapping key to use
        /// </summary>
        public string? MappingKey { get; set; }

        /// <summary>
        /// Gets or sets the placeholder text
        /// </summary>
        public string? Placeholder { get; set; }

        /// <summary>
        /// Gets or sets the default value(s)
        /// </summary>
        public List<string>? DefaultValue { get; set; }

        /// <summary>
        /// Gets or sets the validation rules
        /// </summary>
        public FilterValidation? Validation { get; set; }

        /// <summary>
        /// Gets or sets child fields for grouped filters
        /// </summary>
        public List<FilterFieldMetadata>? ChildFields { get; set; }

        /// <summary>
        /// Gets or sets whether this field is hidden
        /// </summary>
        public bool? IsHidden { get; set; }

        /// <summary>
        /// Initializes a new instance of the FilterFieldMetadata class
        /// </summary>
        public FilterFieldMetadata(string alias, string label, FilterFieldType fieldType)
        {
            Alias = alias;
            Label = label;
            FieldType = fieldType;
        }
    }
}
