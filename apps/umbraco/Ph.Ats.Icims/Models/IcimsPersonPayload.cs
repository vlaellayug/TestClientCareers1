using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Ph.Ats.Icims.Models
{
    /// <summary>
    /// Outbound <c>POST /people</c> payload. Reserved/known properties are first-class so
    /// they cannot be accidentally overwritten by the dynamic extra-fields path. Everything
    /// else — including all <c>fieldXXXXX</c> custom-field values and listnode wrappers —
    /// lands in <see cref="AdditionalProperties"/> via <c>JsonExtensionData</c>.
    /// </summary>
    public sealed class IcimsPersonPayload
    {
        [JsonPropertyName("firstname")]
        public string? FirstName { get; set; }

        [JsonPropertyName("middlename")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? MiddleName { get; set; }

        [JsonPropertyName("lastname")]
        public string? LastName { get; set; }

        [JsonPropertyName("email")]
        public string? Email { get; set; }

        [JsonPropertyName("phones")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<IcimsPhonePayload>? Phones { get; set; }

        [JsonPropertyName("folder")]
        public IcimsListNodeRef? Folder { get; set; }

        // NOTE: `roles` is NOT in DiDi's live person schema (per Schema/PERSON_SCHEMA.md).
        // DiDi.md mentions it but the sandbox /profiledefinitions/v1/person/schema doesn't
        // define it, and iCIMS rejected POST /people with HTTP 400 / errorCode 33 when we
        // sent it. Submission no longer carries roles — the candidate-portal flow has no
        // visibility into the recruiter/employee/hiringmanager flags anyway.

        [JsonPropertyName("externalid")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ExternalId { get; set; }

        /// <summary>
        /// Dynamic property bag for everything the extra-fields mapper writes. iCIMS
        /// accepts any field-id key alongside the reserved ones, so JsonExtensionData
        /// is the cleanest way to flatten the dynamic bits into the same JSON object.
        /// </summary>
        /// <remarks>
        /// System.Text.Json restricts <c>[JsonExtensionData]</c> to one of three property
        /// types: <c>IDictionary&lt;string, JsonElement&gt;</c>, <c>IDictionary&lt;string, object?&gt;</c>,
        /// or <c>JsonObject</c>. The <see cref="JsonObject"/> option compiles but does NOT
        /// flatten — the serialiser emits the object as a nested anonymous block inside the
        /// parent, producing invalid JSON (a bare object literal where a key is expected).
        /// <c>Dictionary&lt;string, object?&gt;</c> is the only shape that flattens correctly
        /// AND accepts <see cref="JsonNode"/> values (which serialise polymorphically through
        /// the object slot). The mapper writes <c>JsonValue</c>/<c>JsonObject</c> instances
        /// directly and they land as siblings of the strongly-typed properties.
        /// </remarks>
        [JsonExtensionData]
        public Dictionary<string, object?> AdditionalProperties { get; set; } = new();
    }

    /// <summary>
    /// A single entry in the <c>phones[]</c> array on the iCIMS people payload.
    /// </summary>
    public sealed class IcimsPhonePayload
    {
        [JsonPropertyName("phonetype")]
        public IcimsListNodeRef PhoneType { get; set; } = new() { Value = "Mobile" };

        [JsonPropertyName("phonenumber")]
        public string PhoneNumber { get; set; } = string.Empty;

        [JsonPropertyName("primary")]
        public bool Primary { get; set; } = true;
    }

    /// <summary>
    /// A writable <c>{ id, value }</c> reference used for folders, listnodes, and status.
    /// </summary>
    public sealed class IcimsListNodeRef
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("value")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Value { get; set; }
    }
}
