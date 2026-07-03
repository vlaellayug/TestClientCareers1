using System.Text.Json.Serialization;

namespace Ph.EasyApply.Abstractions.Models
{
    /// <summary>
    /// Represents the full application form contract returned to the headless front-end.
    /// </summary>
    public sealed record ApplicationFormResponse
    {
        [JsonPropertyName("schemaVersion")]
        public string SchemaVersion { get; init; } = "1.0.0";

        [JsonPropertyName("formType")]
        public string FormType { get; init; } = "jobApplication";

        [JsonPropertyName("formId")]
        public string FormId { get; init; } = string.Empty;

        [JsonPropertyName("provider")]
        public string Provider { get; init; } = string.Empty;

        [JsonPropertyName("locale")]
        public string? Locale { get; init; }

        [JsonPropertyName("job")]
        public ApplicationJobDto Job { get; init; } = new();

        [JsonPropertyName("successPageContent")]
        public ApplicationSuccessPageDto? SuccessPageContent { get; init; }

        [JsonPropertyName("introContent")]
        public ApplicationIntroContentDto? IntroContent { get; init; }

        [JsonPropertyName("alreadyAppliedContent")]
        public ApplicationAlreadyAppliedContentDto? AlreadyAppliedContent { get; init; }

        [JsonPropertyName("features")]
        public IReadOnlyDictionary<string, bool> Features { get; init; } = new Dictionary<string, bool>();

        [JsonPropertyName("security")]
        public ApplicationSecurityDto Security { get; init; } = new();

        [JsonPropertyName("operations")]
        public IReadOnlyDictionary<string, ApplicationOperationDto> Operations { get; init; } = new Dictionary<string, ApplicationOperationDto>();

        [JsonPropertyName("dataSources")]
        public IReadOnlyDictionary<string, ApplicationDataSourceDto> DataSources { get; init; } = new Dictionary<string, ApplicationDataSourceDto>();

        [JsonPropertyName("sections")]
        public IReadOnlyList<ApplicationSectionDto> Sections { get; init; } = [];
    }

    /// <summary>
    /// Contains the minimal job fields we need to display within an application form
    /// </summary>
    /// <remarks>
    /// We don't need the entire job, as that is for the job detail page
    /// </remarks>
    public sealed record ApplicationJobDto
    {
        [JsonPropertyName("jobId")]
        public string JobId { get; init; } = string.Empty;

        [JsonPropertyName("jobReference")]
        public string JobReference { get; init; } = string.Empty;

        [JsonPropertyName("jobTitle")]
        public string JobTitle { get; init; } = string.Empty;

        [JsonPropertyName("locationText")]
        public string? LocationText { get; init; }

        [JsonPropertyName("originalId")]
        public string? OriginalId { get; init; }
    }

    /// <summary>
    /// Contains CMS-authored introductory content for the application form.
    /// </summary>
    public sealed record ApplicationIntroContentDto
    {
        [JsonPropertyName("heading")]
        public string? Heading { get; init; }

        [JsonPropertyName("contentHtml")]
        public string? ContentHtml { get; init; }
    }

    /// <summary>
    /// Contains CMS-authored content shown when the candidate has already applied for the job.
    /// </summary>
    public sealed record ApplicationAlreadyAppliedContentDto
    {
        [JsonPropertyName("heading")]
        public string? Heading { get; init; }

        [JsonPropertyName("contentHtml")]
        public string? ContentHtml { get; init; }
    }

    /// <summary>
    /// Contains content the front-end can display when an application form is requested for a missing job.
    /// </summary>
    public sealed record ApplicationJobNotFoundDto
    {
        [JsonPropertyName("heading")]
        public string? Heading { get; init; }

        [JsonPropertyName("messageHtml")]
        public string? MessageHtml { get; init; }
    }

    /// <summary>
    /// Contains security requirements that the client must follow when interacting with the API.
    /// </summary>
    public sealed record ApplicationSecurityDto
    {
        [JsonPropertyName("antiForgery")]
        public ApplicationAntiForgeryDto AntiForgery { get; init; } = new();
    }

    /// <summary>
    /// Describes how the client should handle antiforgery for protected endpoints.
    /// </summary>
    public sealed record ApplicationAntiForgeryDto
    {
        [JsonPropertyName("required")]
        public bool Required { get; init; }

        [JsonPropertyName("headerName")]
        public string HeaderName { get; init; } = "RequestVerificationToken";

        [JsonPropertyName("tokenMode")]
        public string TokenMode { get; init; } = "provided";
    }

    /// <summary>
    /// Describes a callable API operation referenced elsewhere in the form contract.
    /// </summary>
    public sealed record ApplicationOperationDto
    {
        [JsonPropertyName("method")]
        public string Method { get; init; } = "GET";

        [JsonPropertyName("url")]
        public string Url { get; init; } = string.Empty;

        [JsonPropertyName("enabled")]
        public bool Enabled { get; init; } = true;

        [JsonPropertyName("description")]
        public string? Description { get; init; }
    }

    /// <summary>
    /// Describes how a field should obtain selectable options.
    /// </summary>
    public sealed record ApplicationDataSourceDto
    {
        [JsonPropertyName("sourceMode")]
        public string SourceMode { get; init; } = "static";

        [JsonPropertyName("transport")]
        public ApplicationDataSourceTransportDto? Transport { get; init; }

        [JsonPropertyName("mapping")]
        public ApplicationDataSourceMappingDto? Mapping { get; init; }

        [JsonPropertyName("cache")]
        public bool Cache { get; init; }

        [JsonPropertyName("search")]
        public ApplicationDataSourceSearchDto? Search { get; init; }

        [JsonPropertyName("options")]
        public IReadOnlyList<ApplicationOptionDto> Options { get; init; } = [];
    }

    /// <summary>
    /// Describes the transport settings for a lookup-backed data source.
    /// </summary>
    public sealed record ApplicationDataSourceTransportDto
    {
        [JsonPropertyName("operationRef")]
        public string OperationRef { get; init; } = string.Empty;

        [JsonPropertyName("queryParams")]
        public IReadOnlyList<ApplicationQueryParameterDto> QueryParams { get; init; } = [];
    }

    /// <summary>
    /// Describes how lookup response objects should be mapped to option values and labels.
    /// </summary>
    public sealed record ApplicationDataSourceMappingDto
    {
        [JsonPropertyName("valueField")]
        public string ValueField { get; init; } = "value";

        [JsonPropertyName("labelField")]
        public string LabelField { get; init; } = "label";
    }

    /// <summary>
    /// Describes client-side search behaviour for lookup-backed fields.
    /// </summary>
    public sealed record ApplicationDataSourceSearchDto
    {
        [JsonPropertyName("minChars")]
        public int MinChars { get; init; }
    }

    /// <summary>
    /// Represents a rendered form section or repeatable group.
    /// </summary>
    public sealed record ApplicationSectionDto
    {
        [JsonPropertyName("id")]
        public string Id { get; init; } = string.Empty;

        [JsonPropertyName("heading")]
        public string Heading { get; init; } = string.Empty;

        [JsonPropertyName("text")]
        public string? Text { get; init; }

        [JsonPropertyName("descriptionHtml")]
        public string? DescriptionHtml { get; init; }

        [JsonPropertyName("enabled")]
        public bool Enabled { get; init; } = true;

        [JsonPropertyName("step")]
        public ApplicationStepDto? Step { get; init; }

        [JsonPropertyName("visibility")]
        public ApplicationVisibilityDto? Visibility { get; init; }

        [JsonPropertyName("groupType")]
        public string GroupType { get; init; } = "standard";

        [JsonPropertyName("repeatableConfig")]
        public ApplicationRepeatableConfigDto? RepeatableConfig { get; init; }

        [JsonPropertyName("elements")]
        public IReadOnlyList<ApplicationFieldDto> Elements { get; init; } = [];
    }

    /// <summary>
    /// Describes how a section participates in multi-step rendering.
    /// </summary>
    public sealed record ApplicationStepDto
    {
        [JsonPropertyName("order")]
        public int Order { get; init; }

        [JsonPropertyName("optional")]
        public bool Optional { get; init; }

        [JsonPropertyName("removeIfEmpty")]
        public bool RemoveIfEmpty { get; init; }
    }

    /// <summary>
    /// Describes how a repeatable section can be added or removed by the candidate.
    /// </summary>
    public sealed record ApplicationRepeatableConfigDto
    {
        [JsonPropertyName("minEntries")]
        public int MinEntries { get; init; }

        [JsonPropertyName("maxEntries")]
        public int? MaxEntries { get; init; }

        [JsonPropertyName("atLeastOneRequired")]
        public bool AtLeastOneRequired { get; init; }

        [JsonPropertyName("addButtonText")]
        public string? AddButtonText { get; init; }

        [JsonPropertyName("removeButtonText")]
        public string? RemoveButtonText { get; init; }
    }

    /// <summary>
    /// Represents a single input field in the rendered form contract.
    /// </summary>
    public sealed record ApplicationFieldDto
    {
        /// <summary>
        /// Gets the stable field identifier used for rendering, visibility rules, and submission mapping.
        /// </summary>
        [JsonPropertyName("id")]
        public string Id { get; init; } = string.Empty;

        /// <summary>
        /// Gets the submitted field name that front ends should preserve in the final payload.
        /// </summary>
        [JsonPropertyName("name")]
        public string Name { get; init; } = string.Empty;

        /// <summary>
        /// Gets the logical field grouping, for example core, system, or ATS-specific.
        /// </summary>
        [JsonPropertyName("fieldCategory")]
        public string FieldCategory { get; init; } = "core";

        /// <summary>
        /// Gets the UI control to render, such as text, dropdown, checkbox, or file.
        /// </summary>
        [JsonPropertyName("controlType")]
        public string ControlType { get; init; } = "text";

        /// <summary>
        /// Gets the value shape expected for this field, such as string, date, or file.
        /// </summary>
        [JsonPropertyName("dataType")]
        public string DataType { get; init; } = "string";

        /// <summary>
        /// Gets the candidate-facing label to display for the field.
        /// </summary>
        [JsonPropertyName("label")]
        public string? Label { get; init; }

        /// <summary>
        /// Gets a value indicating whether the field is required by the current form contract.
        /// </summary>
        [JsonPropertyName("required")]
        public bool Required { get; init; }

        /// <summary>
        /// Gets the initial value to pre-populate when the field should start with a non-empty answer.
        /// </summary>
        [JsonPropertyName("defaultValue")]
        public object? DefaultValue { get; init; }

        /// <summary>
        /// Gets placeholder text shown when the field has no entered value.
        /// </summary>
        [JsonPropertyName("placeholder")]
        public string? Placeholder { get; init; }

        /// <summary>
        /// Gets the maximum text length exposed directly on the field for rendering convenience.
        /// </summary>
        [JsonPropertyName("maxLength")]
        public int? MaxLength { get; init; }

        /// <summary>
        /// Gets the browser autocomplete hint, when one should be applied to the input element.
        /// </summary>
        [JsonPropertyName("autocomplete")]
        public string? Autocomplete { get; init; }

        /// <summary>
        /// Gets short helper copy that can be shown alongside the field.
        /// </summary>
        [JsonPropertyName("helpText")]
        public string? HelpText { get; init; }

        /// <summary>
        /// Gets richer CMS-authored HTML guidance associated with the field.
        /// </summary>
        [JsonPropertyName("descriptionHtml")]
        public string? DescriptionHtml { get; init; }

        /// <summary>
        /// Gets provider metadata that should be echoed back during submission when present.
        /// </summary>
        [JsonPropertyName("questionMetadata")]
        public ApplicationQuestionMetadataDto? QuestionMetadata { get; init; }

        /// <summary>
        /// Gets inline selectable options for select-like controls when the values are already known.
        /// </summary>
        [JsonPropertyName("options")]
        public IReadOnlyList<ApplicationOptionDto> Options { get; init; } = [];

        /// <summary>
        /// Gets the key of a lookup-backed data source when options should be resolved dynamically.
        /// </summary>
        [JsonPropertyName("dataSourceRef")]
        public string? DataSourceRef { get; init; }

        /// <summary>
        /// Gets browser-friendly validation rules the client should enforce locally.
        /// </summary>
        [JsonPropertyName("validation")]
        public ApplicationValidationDto? Validation { get; init; }

        /// <summary>
        /// Gets API-backed validation metadata for fields that must call the back end to validate.
        /// </summary>
        [JsonPropertyName("apiValidation")]
        public ApplicationApiValidationDto? ApiValidation { get; init; }

        /// <summary>
        /// Gets conditional visibility rules that determine whether the field should be shown.
        /// </summary>
        [JsonPropertyName("visibility")]
        public ApplicationVisibilityDto? Visibility { get; init; }

        /// <summary>
        /// Optional client-side UI rendering hints. Null when no hints apply.
        /// </summary>
        /// <remarks>
        /// This is the strongly-typed replacement for the legacy <c>behaviour</c> bag.
        /// The contract intentionally does not carry server-side ATS mapping state
        /// (e.g. iCIMS / SuccessFactors field ids, OData wraps, payload-stage flags) —
        /// those are private to the back-end submission mappers.
        /// </remarks>
        [JsonPropertyName("uiHints")]
        public ApplicationUiHintsDto? UiHints { get; init; }

        /// <summary>
        /// Gets file upload rules when the field uses a file-based control.
        /// </summary>
        [JsonPropertyName("fileSettings")]
        public ApplicationFileSettingsDto? FileSettings { get; init; }
    }

    /// <summary>
    /// Strongly-typed client-side UI rendering hints for a field. Replaces the legacy
    /// free-form <c>behaviour</c> dictionary. Each property is optional and only set
    /// when the hint genuinely applies to that field.
    /// </summary>
    /// <remarks>
    /// Server-side ATS mapping state (iCIMS / SuccessFactors field ids, OData wraps,
    /// payload-stage flags, etc.) does NOT belong here — it stays private to the
    /// back-end submission mappers. This DTO is for hints the front end consumes when
    /// rendering or pre-populating a field.
    /// </remarks>
    public sealed record ApplicationUiHintsDto
    {
        /// <summary>
        /// Mobile virtual-keyboard hint, e.g. <c>numeric</c>. Maps to the HTML
        /// <c>inputmode</c> attribute on the rendered input element.
        /// </summary>
        [JsonPropertyName("inputMode")]
        public string? InputMode { get; init; }

        /// <summary>
        /// True when the field is part of a survey / voluntary-disclosure block (Ashby
        /// EEOC questions). Front ends may render these differently from required core
        /// fields.
        /// </summary>
        [JsonPropertyName("isSurveyField")]
        public bool? IsSurveyField { get; init; }

        /// <summary>
        /// Identifies a client-side value resolver. When set, the front end resolves
        /// the field value from client state rather than user input. Currently the
        /// only published resolver is <c>sessionReferrerToken</c> (Greenhouse referrer
        /// tracking).
        /// </summary>
        [JsonPropertyName("valueResolver")]
        public string? ValueResolver { get; init; }

        /// <summary>
        /// For value-resolver fields: where to read the stored value from. Currently
        /// only <c>sessionStorage</c> is published.
        /// </summary>
        [JsonPropertyName("storageType")]
        public string? StorageType { get; init; }

        /// <summary>
        /// For value-resolver fields: the storage key the client should read.
        /// </summary>
        [JsonPropertyName("storageKey")]
        public string? StorageKey { get; init; }

        /// <summary>
        /// For value-resolver fields: when the stored value is a JSON object, the
        /// property within that object to extract.
        /// </summary>
        [JsonPropertyName("propertyName")]
        public string? PropertyName { get; init; }

        /// <summary>
        /// Fallback value used when the resolver yields no value, or as the default
        /// submitted value for hidden fields. The mock submission generator also reads
        /// this for hidden fields during dev autofill.
        /// </summary>
        [JsonPropertyName("fallbackValue")]
        public object? FallbackValue { get; init; }
    }

    /// <summary>
    /// Carries provider-specific question metadata that must flow back during submission.
    /// </summary>
    public sealed record ApplicationQuestionMetadataDto
    {
        /// <summary>
        /// Gets the provider question identifier that links the generic field back to the original ATS question.
        /// </summary>
        [JsonPropertyName("questionKey")]
        public string? QuestionKey { get; init; }

        /// <summary>
        /// Gets the provider question set or group identifier when the ATS organizes questions into sets.
        /// </summary>
        [JsonPropertyName("questionSetKey")]
        public string? QuestionSetKey { get; init; }

        /// <summary>
        /// Gets the provider question type used when reconstructing ATS-specific answers.
        /// </summary>
        [JsonPropertyName("questionType")]
        public string? QuestionType { get; init; }

        /// <summary>
        /// Gets the provider-defined question ordering value when one needs to be preserved.
        /// </summary>
        [JsonPropertyName("questionOrder")]
        public string? QuestionOrder { get; init; }

        /// <summary>
        /// Gets the provider option identifier for a specific selectable answer.
        /// </summary>
        [JsonPropertyName("optionKey")]
        public string? OptionKey { get; init; }

        /// <summary>
        /// Gets the display order for the question or option when the provider supplies one.
        /// </summary>
        [JsonPropertyName("displayOrder")]
        public int? DisplayOrder { get; init; }
    }

    /// <summary>
    /// Represents a selectable option for a field or lookup response.
    /// </summary>
    public sealed record ApplicationOptionDto
    {
        /// <summary>
        /// Gets the submitted value for this selectable option.
        /// </summary>
        [JsonPropertyName("value")]
        public string Value { get; init; } = string.Empty;

        /// <summary>
        /// Gets the candidate-facing label for this selectable option.
        /// </summary>
        [JsonPropertyName("label")]
        public string Label { get; init; } = string.Empty;

        /// <summary>
        /// Gets provider metadata for this option that should flow back on submission when present.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("questionMetadata")]
        public ApplicationQuestionMetadataDto? QuestionMetadata { get; init; }
    }

    /// <summary>
    /// Describes browser-friendly validation rules surfaced in the form contract.
    /// </summary>
    public sealed record ApplicationValidationDto
    {
        /// <summary>
        /// Gets a value indicating whether the field must contain a value to be considered valid.
        /// </summary>
        [JsonPropertyName("required")]
        public bool Required { get; init; }

        /// <summary>
        /// Gets the regular expression pattern the client should validate against, when applicable.
        /// </summary>
        [JsonPropertyName("pattern")]
        public string? Pattern { get; init; }

        /// <summary>
        /// Gets the minimum permitted text length for the field value.
        /// </summary>
        [JsonPropertyName("minLength")]
        public int? MinLength { get; init; }

        /// <summary>
        /// Gets the maximum permitted text length for the field value.
        /// </summary>
        [JsonPropertyName("maxLength")]
        public int? MaxLength { get; init; }

        /// <summary>
        /// Gets the validation message the client can display when a local rule fails.
        /// </summary>
        [JsonPropertyName("message")]
        public string? Message { get; init; }
    }

    /// <summary>
    /// Describes an API-backed validation rule that the client may need to call.
    /// </summary>
    public sealed record ApplicationApiValidationDto
    {
        /// <summary>
        /// Gets a value indicating whether API validation is active for the field.
        /// </summary>
        [JsonPropertyName("enabled")]
        public bool Enabled { get; init; }

        /// <summary>
        /// Gets the operation key that resolves to the validation endpoint in the form contract.
        /// </summary>
        [JsonPropertyName("operationRef")]
        public string OperationRef { get; init; } = string.Empty;

        /// <summary>
        /// Gets when the client should trigger API validation, for example on blur, submit, or both.
        /// </summary>
        [JsonPropertyName("mode")]
        public string Mode { get; init; } = "submit";

        /// <summary>
        /// Gets how the client should build the validation request.
        /// </summary>
        [JsonPropertyName("request")]
        public ApplicationApiValidationRequestDto? Request { get; init; }

        /// <summary>
        /// Gets how the client should read validity and messaging from the validation response.
        /// </summary>
        [JsonPropertyName("response")]
        public ApplicationApiValidationResponseDto? Response { get; init; }
    }

    /// <summary>
    /// Describes which query parameters should be sent to an API-backed validation operation.
    /// </summary>
    public sealed record ApplicationApiValidationRequestDto
    {
        /// <summary>
        /// Gets the query parameter mappings used to populate the validation request.
        /// </summary>
        [JsonPropertyName("queryParams")]
        public IReadOnlyList<ApplicationQueryParameterDto> QueryParams { get; init; } = [];
    }

    /// <summary>
    /// Describes which response fields contain validation state for an API-backed validation call.
    /// </summary>
    public sealed record ApplicationApiValidationResponseDto
    {
        /// <summary>
        /// Gets the response field name containing the validation success flag.
        /// </summary>
        [JsonPropertyName("validField")]
        public string ValidField { get; init; } = "isValid";

        /// <summary>
        /// Gets the response field name containing the validation message to display.
        /// </summary>
        [JsonPropertyName("messageField")]
        public string MessageField { get; init; } = "message";
    }

    /// <summary>
    /// Describes conditional rendering rules for a section or field.
    /// </summary>
    public sealed record ApplicationVisibilityDto
    {
        /// <summary>
        /// Gets rules that must all pass for the field or section to remain visible.
        /// </summary>
        [JsonPropertyName("all")]
        public IReadOnlyList<ApplicationVisibilityRuleDto> All { get; init; } = [];

        /// <summary>
        /// Gets rules where any single match is enough for the field or section to remain visible.
        /// </summary>
        [JsonPropertyName("any")]
        public IReadOnlyList<ApplicationVisibilityRuleDto> Any { get; init; } = [];

        /// <summary>
        /// Gets the client action to apply when the field or section becomes hidden.
        /// </summary>
        [JsonPropertyName("onHide")]
        public string? OnHide { get; init; }
    }

    /// <summary>
    /// Represents a single conditional visibility rule.
    /// </summary>
    public sealed record ApplicationVisibilityRuleDto
    {
        /// <summary>
        /// Gets the rule type, such as featureFlag, fieldValue, or fieldHasAnyValue.
        /// </summary>
        [JsonPropertyName("type")]
        public string Type { get; init; } = string.Empty;

        /// <summary>
        /// Gets the feature flag key referenced by feature-flag visibility rules.
        /// </summary>
        [JsonPropertyName("flag")]
        public string? Flag { get; init; }

        /// <summary>
        /// Gets the field identifier referenced by field-based visibility rules.
        /// </summary>
        [JsonPropertyName("fieldId")]
        public string? FieldId { get; init; }

        /// <summary>
        /// Gets the comparison operator for value-based visibility rules.
        /// </summary>
        [JsonPropertyName("operator")]
        public string? Operator { get; init; }

        /// <summary>
        /// Gets the single comparison value used by rules such as equals or notEquals.
        /// </summary>
        [JsonPropertyName("value")]
        public string? Value { get; init; }

        /// <summary>
        /// Gets the comparison values used by rules such as in or notIn.
        /// </summary>
        [JsonPropertyName("values")]
        public IReadOnlyList<string> Values { get; init; } = [];
    }

    /// <summary>
    /// Represents a parameter mapping used when the client calls a lookup or validation operation.
    /// </summary>
    public sealed record ApplicationQueryParameterDto
    {
        [JsonPropertyName("name")]
        public string Name { get; init; } = string.Empty;

        [JsonPropertyName("source")]
        public string Source { get; init; } = string.Empty;

        [JsonPropertyName("fieldId")]
        public string? FieldId { get; init; }

        [JsonPropertyName("contextKey")]
        public string? ContextKey { get; init; }
    }

    /// <summary>
    /// Describes how a file field should be handled by the client.
    /// </summary>
    public sealed record ApplicationFileSettingsDto
    {
        /// <summary>
        /// Gets the allowed file extensions the client should accept for upload.
        /// </summary>
        [JsonPropertyName("acceptedExtensions")]
        public IReadOnlyList<string> AcceptedExtensions { get; init; } = [];

        /// <summary>
        /// Gets the allowed MIME types the client should accept for upload.
        /// </summary>
        [JsonPropertyName("acceptedMimeTypes")]
        public IReadOnlyList<string> AcceptedMimeTypes { get; init; } = [];

        /// <summary>
        /// Gets the maximum permitted file size, in megabytes.
        /// </summary>
        [JsonPropertyName("maxFileSizeMb")]
        public int? MaxFileSizeMb { get; init; }

        /// <summary>
        /// Gets the maximum number of files that may be submitted for this field.
        /// </summary>
        [JsonPropertyName("maxFiles")]
        public int? MaxFiles { get; init; }

        /// <summary>
        /// Gets how the client should collect input, for example file or fileOrText.
        /// </summary>
        [JsonPropertyName("inputMode")]
        public string InputMode { get; init; } = "file";

        /// <summary>
        /// Gets a value indicating whether uploaded files may also be sent through CV parsing flows.
        /// </summary>
        [JsonPropertyName("parseEnabled")]
        public bool ParseEnabled { get; init; }

        /// <summary>
        /// Gets a value indicating whether this file should be preserved in draft state when drafts are supported.
        /// </summary>
        [JsonPropertyName("saveInDraft")]
        public bool SaveInDraft { get; init; }

        /// <summary>
        /// Gets a value indicating whether this file may be reused as the last-used upload for convenience.
        /// </summary>
        [JsonPropertyName("saveAsLastUsed")]
        public bool SaveAsLastUsed { get; init; }
    }
}
