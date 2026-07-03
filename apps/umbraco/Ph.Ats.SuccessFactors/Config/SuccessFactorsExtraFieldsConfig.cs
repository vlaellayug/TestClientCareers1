namespace Ph.Ats.SuccessFactors.Config
{
    /// <summary>
    /// Tenant-specific extension to the SuccessFactors EasyApply form. Lets a deployment add
    /// extra candidate / job-application fields and their lookup picklists without code changes.
    /// </summary>
    public sealed class SuccessFactorsExtraFieldsConfig
    {
        /// <summary>
        /// Configuration section name (relative to the PhCreative root).
        /// </summary>
        public const string ConfigSectionName = "SuccessFactors:ExtraFields";

        /// <summary>
        /// Optional allow-list of SAP <c>templateEntityName</c> values this config applies to.
        /// Empty means it applies to every requisition served by this deployment.
        /// </summary>
        public List<string> AppliesToTemplateEntities { get; set; } = new();

        /// <summary>
        /// Form sections, each owning its own field list. The section a field sits under
        /// controls where it renders on the form; the field's <c>Stage</c> still drives
        /// submission routing into the candidate vs. job application OData entities.
        /// </summary>
        /// <remarks>
        /// Mirrors the iCIMS <c>IcimsEasyApplyConfig.ExtraFields.Sections[]</c> shape so
        /// editors familiar with one config understand the other. The previous flat
        /// <c>Fields[]</c> shape produced duplicate FieldIds on the rendered form whenever
        /// a field used <c>Stage = "both"</c>; nesting per section forces each rendered
        /// instance to be a distinct entry.
        /// </remarks>
        public List<SuccessFactorsSectionDefinition> Sections { get; set; } = new();

        /// <summary>
        /// SAP picklists exposed as data sources for the front-end. The data source key (not the
        /// raw picklist id) is what the FE requests, so clients cannot resolve arbitrary picklists.
        /// </summary>
        public List<SuccessFactorsExtraPicklistDefinition> Picklists { get; set; } = new();

        /// <summary>
        /// Tenant-configured static option lists exposed as data sources for select-style fields.
        /// Use these when SAP validates a raw string value but does not expose a backing picklist.
        /// </summary>
        public List<SuccessFactorsExtraStaticDataSourceDefinition> StaticDataSources { get; set; } = new();

        /// <summary>
        /// Enumerates every field across every section, paired with the section it belongs
        /// to. Convenience for consumers (validator, submission mapper, adapter) that need a
        /// flat view.
        /// </summary>
        public IEnumerable<(SuccessFactorsSectionDefinition Section, SuccessFactorsExtraFieldDefinition Field)> AllFields() =>
            Sections.SelectMany(s => s.Fields.Select(f => (s, f)));
    }

    /// <summary>
    /// Definition of a single extra field surfaced on the EasyApply form.
    /// </summary>
    public sealed class SuccessFactorsExtraFieldDefinition
    {
        /// <summary>
        /// Stable identifier exposed on the neutral form contract.
        /// </summary>
        public required string FieldId { get; set; }

        /// <summary>
        /// Target SAP property name on the OData entity (e.g. <c>cust_gender</c>, <c>County</c>).
        /// </summary>
        public required string SapField { get; set; }

        /// <summary>
        /// Where the value should land. <c>candidate</c>, <c>jobApplication</c>, or <c>both</c>.
        /// </summary>
        public string Stage { get; set; } = StageJobApplication;

        /// <summary>
        /// Neutral control type (<c>text</c>, <c>textarea</c>, <c>select</c>, <c>checkbox</c>, <c>number</c>, <c>tel</c>, <c>email</c>, <c>date</c>).
        /// </summary>
        public string ControlType { get; set; } = "text";

        /// <summary>
        /// Neutral data type (<c>string</c>, <c>number</c>, <c>boolean</c>, <c>date</c>).
        /// </summary>
        public string DataType { get; set; } = "string";

        /// <summary>
        /// Optional fallback label. SAP metadata label wins when available.
        /// </summary>
        public string? Label { get; set; }

        /// <summary>
        /// Whether the field is required client-side. SAP <c>templateRequired</c> still wins if it is set.
        /// </summary>
        public bool Required { get; set; }

        /// <summary>
        /// Optional render-order weight within the field's section. Lower values render earlier.
        /// Used to interleave extra fields with the metadata-driven core fields (e.g. placing
        /// <c>address2</c> directly after <c>addressLine1</c>). When unset, the field keeps the
        /// legacy behaviour of rendering after the core fields, in declaration order.
        /// </summary>
        public int? Order { get; set; }

        /// <summary>
        /// How the value should be wrapped when written into the SAP OData payload.
        /// One of <c>raw</c>, <c>picklist</c>, <c>reference</c>, <c>navEntity</c>, <c>constant</c>, <c>boolean</c>, <c>number</c>.
        /// </summary>
        public string Wrap { get; set; } = WrapRaw;

        /// <summary>
        /// Required when <see cref="Wrap"/> is <c>navEntity</c> — names the SAP entity (e.g. <c>SFOData.PicklistOption</c>).
        /// </summary>
        public string? NavEntityName { get; set; }

        /// <summary>
        /// Required when <see cref="Wrap"/> is <c>constant</c> — value to emit regardless of submitted input.
        /// </summary>
        public string? ConstantValue { get; set; }

        /// <summary>
        /// Lookup data source key (for <see cref="ControlType"/>=<c>select</c>). Must resolve to either a built-in
        /// source or an entry in <see cref="SuccessFactorsExtraFieldsConfig.Picklists"/>.
        /// </summary>
        public string? DataSourceRef { get; set; }

        /// <summary>
        /// Optional conditional visibility. Maps directly to <c>visibility.fieldValue</c> on the neutral schema.
        /// </summary>
        public SuccessFactorsExtraVisibility? VisibleWhen { get; set; }

        /// <summary>
        /// Optional max length (text / textarea).
        /// </summary>
        public int? MaxLength { get; set; }

        /// <summary>
        /// When true, the field is only emitted if SAP merged metadata reports it as creatable.
        /// Defaults to false because tenant extra-field configuration is treated as an explicit override
        /// for fields that SAP metadata may not advertise reliably.
        /// </summary>
        public bool RequireSapMetadataSupport { get; set; }

        public const string StageCandidate = "candidate";
        public const string StageJobApplication = "jobApplication";
        public const string StageBoth = "both";

        public const string WrapRaw = "raw";
        public const string WrapPicklist = "picklist";
        public const string WrapReference = "reference";
        public const string WrapNavEntity = "navEntity";
        public const string WrapConstant = "constant";
        public const string WrapBoolean = "boolean";
        public const string WrapNumber = "number";
    }

    /// <summary>
    /// Conditional visibility rule for an extra field, expressed against another field's value.
    /// </summary>
    public sealed class SuccessFactorsExtraVisibility
    {
        public required string FieldId { get; set; }

        /// <summary>
        /// Comparison operator. <c>equals</c>, <c>notEquals</c>, <c>in</c>, or <c>notIn</c>.
        /// </summary>
        public string Operator { get; set; } = "equals";

        public string? Value { get; set; }

        public List<string>? Values { get; set; }
    }

    /// <summary>
    /// Definition of a SAP picklist exposed as a lookup data source.
    /// </summary>
    public sealed class SuccessFactorsExtraPicklistDefinition
    {
        /// <summary>
        /// FE-facing data source key (e.g. <c>areasOfUk</c>). This is the only handle the client can request;
        /// the raw <see cref="PicklistId"/> is never accepted from the wire.
        /// </summary>
        public required string DataSourceRef { get; set; }

        /// <summary>
        /// SAP picklist id (e.g. <c>STATE_GBR</c>, <c>RCM/EC_Gender</c>, <c>yesNo</c>).
        /// </summary>
        public required string PicklistId { get; set; }

        /// <summary>
        /// Optional cascade — id of another field whose value drives the parent code.
        /// </summary>
        public string? ParentFieldId { get; set; }

        /// <summary>
        /// Query-parameter name the front-end uses to pass the parent code.
        /// </summary>
        public string ParentQueryParamName { get; set; } = "parentCode";

        /// <summary>
        /// What the parent value represents. <c>id</c> (option id) or <c>externalCode</c>.
        /// SAP cascading picklists generally need the parent's external code.
        /// </summary>
        public string ParentValueSource { get; set; } = ParentValueSourceId;

        /// <summary>
        /// Whether the FE may cache results.
        /// </summary>
        public bool Cacheable { get; set; } = true;

        public const string ParentValueSourceId = "id";
        public const string ParentValueSourceExternalCode = "externalCode";
    }

    /// <summary>
    /// Definition of a static data source exposed directly in the form contract.
    /// </summary>
    public sealed class SuccessFactorsExtraStaticDataSourceDefinition
    {
        /// <summary>
        /// FE-facing data source key (e.g. <c>fullPartTimePreferences</c>).
        /// </summary>
        public required string DataSourceRef { get; set; }

        /// <summary>
        /// Whether the FE may cache results.
        /// </summary>
        public bool Cacheable { get; set; } = true;

        /// <summary>
        /// Options to render for this data source.
        /// </summary>
        public List<SuccessFactorsExtraStaticOptionDefinition> Options { get; set; } = new();
    }

    /// <summary>
    /// A single static option for a configured data source.
    /// </summary>
    public sealed class SuccessFactorsExtraStaticOptionDefinition
    {
        public required string Value { get; set; }

        public required string Label { get; set; }
    }
}
