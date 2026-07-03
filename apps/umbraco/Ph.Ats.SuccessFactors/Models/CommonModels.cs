using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Ph.Ats.SuccessFactors.Models
{
    // Ensures the generic service knows how to access the 'd' object
    public interface ISapODataResponse<TItem>
    {
        SapWrapper<TItem> Data { get; }
    }

    /// <summary>
    /// A generic wrapper for SAP OData responses containing results and pagination.
    /// </summary>
    /// <typeparam name="T">The type of the result (e.g. JobRequisition, PicklistOption)</typeparam>
    public sealed class SapWrapper<T>
    {
        [JsonPropertyName("results")]
        public List<T> Results { get; set; } = [];

        [JsonIgnore]
        public bool HasResults => this.Results.Count > 0;

        [JsonPropertyName("__next")]
        public string? NextUrl { get; set; }

        [JsonIgnore]
        public bool HasNextUrl => !string.IsNullOrEmpty(this.NextUrl);
    }

    /// <summary>
    /// Generic Wrapper for nested SAP Lists (handles { "results": [...] })
    /// </summary>
    /// <typeparam name="T">The type of the result</typeparam>
    public sealed class SapListWrapper<T>
    {
        /// <summary>
        /// Gets the results of the list.
        /// </summary>
        [JsonPropertyName("results")]
        public List<T>? Results { get; set; }

        /// <summary>
        /// Gets a value indicating whether the list contains any results.
        /// </summary>
        [JsonIgnore]
        [MemberNotNullWhen(returnValue: true, nameof(Results))]
        public bool HasResults => this.Results != null && this.Results.Count > 0;

        public override string ToString() => HasResults ? string.Join(", ", Results!) : "No Results";
    }

    /// <summary>
    /// Generic SAP SuccessFactors OData v2 root response:
    /// { "d": { "results": [...], "__next": "..." } }
    /// </summary>
    public sealed class SapODataResponse<TItem> : ISapODataResponse<TItem>
    {
        [JsonPropertyName("d")]
        public SapWrapper<TItem> Data { get; set; } = new();
    }

    /// <summary>
    /// Generic SAP OData v2 single-entity response:
    /// { "d": { ...entity fields... } }
    /// </summary>
    public sealed class SapODataSingleResponse<T>
    {
        [JsonPropertyName("d")]
        public T Data { get; set; } = default!;
    }

    /// <summary>
    /// Represents a tag object like { "label": "TagName" }.
    /// </summary>
    public sealed class Tag
    {
        /// <summary>
        /// The tag name
        /// </summary>
        [JsonPropertyName("label")]
        public required string Label { get; set; }

        public override string ToString() => Label;
    }

    public sealed class Country
    {
        [JsonPropertyName("code")]
        public required string Iso3Code { get; set; }

        [JsonPropertyName("twoCharCountryCode")]
        public required string Iso2Code { get; set; }

        [JsonPropertyName("externalName_defaultValue")]
        public string? ExternalName { get; set; }

        [JsonPropertyName("externalName_en_GB")]
        public string? ExternalName_GB { get; set; }

        [JsonPropertyName("externalName_en_US")]
        public string? ExternalName_US { get; set; }

        [JsonIgnore]
        public string Name => this.ExternalName_GB ?? this.ExternalName_GB ?? this.ExternalName ?? this.Iso3Code;

        public override string ToString() => $"{this.Name} ({this.Iso2Code})";
    }


    /// <summary>
    /// Represents an OData "reference" object like { "id": "20551" }.
    /// Used for fields such as state, source, etc. that must be sent as an object.
    /// </summary>
    public sealed class SapRef
    {
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        // Returns null if the string is null, empty, or just whitespace
        public static SapRef? FromId(string? id) => !string.IsNullOrWhiteSpace(id) ? new() { Id = id.Trim() } : null;

        public override string ToString() => Id;
    }

    /// <summary>
    /// Represents an OData Navigation Property inline reference.
    /// Used for Picklists (veteranStatus, gender, etc.) and deep-linking entities.
    /// Formats as: { "__metadata": { "type": "SFOData.EntityName" }, "id": "5351" }
    /// </summary>
    /// <remarks>
    /// The URI-link form ({ "__metadata": { "uri": "PicklistOption(5351)" } }) parses for SAP
    /// but its validator still treats the field as missing on JobApplication create, surfacing
    /// as "<field> required for external candidate". The inline { type, id } form binds correctly.
    /// </remarks>
    public sealed class SapNav
    {
        [JsonPropertyName("__metadata")]
        public SapMetadata Metadata { get; set; } = new();

        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Creates a Navigation reference to a standard PicklistOption.
        /// Use this for fields like veteranStatus, gender, etc.
        /// </summary>
        public static SapNav? FromPicklist(string? id) => FromEntity("PicklistOption", id);

        /// <summary>
        /// Creates a Navigation reference to a specific entity type (e.g. JobRequisition, User).
        /// </summary>
        public static SapNav? FromEntity(string entityName, string? id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;

            return new SapNav
            {
                Id = id.Trim(),
                Metadata = new SapMetadata
                {
                    Type = $"SFOData.{entityName}"
                }
            };
        }

        public sealed class SapMetadata
        {
            [JsonPropertyName("type")]
            public string Type { get; set; } = string.Empty;
        }

        public override string ToString() => $"{Metadata.Type}({Id})";
    }

    /* --- Error Related Classes --- */

    /// <summary>
    /// Root OData error response:
    /// { "error": { ... } }
    /// </summary>
    public sealed class SapODataErrorResponse
    {
        [JsonPropertyName("error")]
        public required SapODataError Error { get; set; }

        public override string ToString() => Error.ToString();
    }

    /// <summary>
    /// The error object inside the response.
    /// </summary>
    public sealed class SapODataError
    {
        [JsonPropertyName("code")]
        public string? Code { get; set; }

        [JsonPropertyName("message")]
        public required SapODataErrorMessage Message { get; set; }

        public override string ToString() => $"{Code}: {Message?.Value}";
    }

    /// <summary>
    /// Localized error message.
    /// </summary>
    public sealed class SapODataErrorMessage
    {
        [JsonPropertyName("lang")]
        public string? Lang { get; set; }

        [JsonPropertyName("value")]
        public string Value { get; set; } = string.Empty;

        public override string ToString() => Value;
    }
}
