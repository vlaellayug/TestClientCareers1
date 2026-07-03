using System.Text.Json.Serialization;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Defines the types of Azure Search OData queries
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FilterQueryKind
    {
        /// <summary>
        /// Direct field filter: Field eq 'value'
        /// </summary>
        Simple,

        /// <summary>
        /// Boolean field filter: Field eq true
        /// </summary>
        Boolean,

        /// <summary>
        /// Nested collection with any(): Collection/any(x: x/Field eq 'value')
        /// </summary>
        ComplexTypeCollection,

        /// <summary>
        /// Full-text search (uses search parameter, not OData filter)
        /// </summary>
        Search
    }

    /// <summary>
    /// Metadata for constructing Azure Search OData queries
    /// </summary>
    public class FilterQuery
    {
        /// <summary>
        /// The Azure Search index field path (e.g., "Locations/Country", "ContractType")
        /// </summary>
        public string? FieldPath { get; set; }

        /// <summary>
        /// The type of query to construct
        /// </summary>
        public FilterQueryKind QueryKind { get; set; }
    }

    /// <summary>
    /// Represents a filter field with UI configuration metadata
    /// </summary>
    public class FilterField
    {
        /// <summary>
        /// Gets or sets the display name for the filter (will be localized in future)
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the URL parameter alias (from JobSearchCriteria.Qs* constants)
        /// </summary>
        public string Alias { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the UI control type
        /// </summary>
        public FilterFieldType FieldType { get; set; }

        /// <summary>
        /// Gets or sets the available values for this filter
        /// </summary>
        public List<FilterValue> Values { get; set; } = [];

        /// <summary>
        /// Gets or sets the aliases of the parent filters this depends on, ordered most-specific first (null if no dependency).
        /// The frontend should use the first parent in this list that has an active selection.
        /// </summary>
        public List<string>? DependsOn { get; set; }

        /// <summary>
        /// Gets or sets which mappings to use from the mappings object (e.g., "regionToCity", "countryToCity").
        /// Positionally aligned with <see cref="DependsOn"/>: index i is the mapping to apply when DependsOn[i] is the active parent.
        /// </summary>
        public List<string>? MappingKey { get; set; }

        /// <summary>
        /// Gets or sets the placeholder text for textbox/range fields
        /// </summary>
        public string? Placeholder { get; set; }

        /// <summary>
        /// Gets or sets the default selected value(s) - supports both single and multi-select
        /// </summary>
        public List<string>? DefaultValue { get; set; }

        /// <summary>
        /// Gets or sets the validation rules for range/textbox fields
        /// </summary>
        public FilterValidation? Validation { get; set; }

        /// <summary>
        /// Gets or sets child fields for grouped filters (e.g., geolocation)
        /// Used for complex field types like GeoLocation that contain multiple sub-fields
        /// </summary>
        public List<FilterField>? ChildFields { get; set; }

        /// <summary>
        /// Gets or sets whether this field should be hidden from UI (used internally by frontend)
        /// </summary>
        public bool? IsHidden { get; set; }

        /// <summary>
        /// Gets or sets query metadata for frontend to construct Azure Search OData filters
        /// </summary>
        public FilterQuery? Query { get; set; }

        /// <summary>
        /// Gets or sets whether this field supports faceted counts from Azure Search
        /// When true, the Values will include Count properties with the number of matching documents
        /// </summary>
        public bool Facetable { get; set; }
    }
}
