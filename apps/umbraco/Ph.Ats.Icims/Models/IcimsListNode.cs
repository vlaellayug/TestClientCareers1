using System.Text.Json.Serialization;

namespace Ph.Ats.Icims.Models
{
    /// <summary>
    /// A "ListNode"-shaped value returned by the iCIMS API — used for pick-list / enumeration fields.
    /// </summary>
    /// <example>
    /// <code>
    /// "folder": { "id": "D31001", "formattedvalue": "Approved", "value": "Approved" }
    /// </code>
    /// </example>
    public sealed class IcimsListNode
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("value")]
        public string? Value { get; set; }

        [JsonPropertyName("formattedvalue")]
        public string? FormattedValue { get; set; }
    }

    /// <summary>
    /// A reference to a person profile (recruiter, hiring manager, HRBP, etc.).
    /// </summary>
    public sealed class IcimsPersonRef
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("value")]
        public string? Value { get; set; }

        [JsonPropertyName("profile")]
        public string? Profile { get; set; }
    }

    /// <summary>
    /// A reference to a company / business-unit profile. Used by hierarchy fields
    /// (T0–T6) and the legal-entity field.
    /// </summary>
    public sealed class IcimsCompanyRef
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("value")]
        public string? Value { get; set; }

        [JsonPropertyName("profile")]
        public string? Profile { get; set; }
    }

    /// <summary>
    /// A job location entry — a company id paired with a specific address lookup.
    /// </summary>
    public sealed class IcimsJobLocation
    {
        [JsonPropertyName("companyid")]
        public long CompanyId { get; set; }

        [JsonPropertyName("address")]
        public string? Address { get; set; }

        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("value")]
        public string? Value { get; set; }

        /// <summary>
        /// Populated post-fetch by <c>IcimsJobBoardService</c> with the structured address
        /// fetched from <c>/companies/{companyId}/fields/addresses/{id}</c>. Null when the
        /// lookup hasn't happened or failed.
        /// </summary>
        [JsonIgnore]
        public IcimsAddress? Resolved { get; set; }
    }

    /// <summary>
    /// An entry in the <c>additionallocations</c> field group.
    /// </summary>
    public sealed class IcimsAdditionalLocation
    {
        [JsonPropertyName("entry")]
        public long Entry { get; set; }

        [JsonPropertyName("location")]
        public IcimsJobLocation? Location { get; set; }
    }

    /// <summary>
    /// A HATEOAS-style link returned alongside iCIMS resources.
    /// </summary>
    public sealed class IcimsLink
    {
        [JsonPropertyName("rel")]
        public string? Rel { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }
}
