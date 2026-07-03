namespace Ph.Ats.Icims.Config
{
    /// <summary>
    /// Definition of a single iCIMS Easy Apply form field. Maps a stable FE-facing
    /// <see cref="FieldId"/> onto an iCIMS API property name (<see cref="IcimsField"/>),
    /// declaring how the value should be serialised (<see cref="Wrap"/>) and which
    /// outbound payload it lands on (<see cref="Stage"/>).
    /// </summary>
    public sealed class IcimsExtraFieldDefinition
    {
        /// <summary>
        /// Stable identifier exposed on the generic form contract. Also referenced by
        /// <see cref="VisibleWhen"/> when other fields gate this one's visibility.
        /// </summary>
        public required string FieldId { get; set; }

        /// <summary>
        /// Target iCIMS property name on the API entity. Examples: <c>firstname</c>,
        /// <c>email</c>, <c>field29518</c>. Reserved property names (<c>firstname</c> /
        /// <c>lastname</c> / <c>email</c> / <c>phones</c> / <c>folder</c> / <c>roles</c>)
        /// are recognised by the mapper and routed onto strongly-typed payload members
        /// instead of the dynamic dictionary.
        /// </summary>
        public required string IcimsField { get; set; }

        /// <summary>
        /// Which outbound payload the value lands on. <c>person</c> (the <c>/people</c>
        /// payload), <c>workflow</c> (the <c>/applicantworkflows</c> payload), or <c>both</c>.
        /// </summary>
        public string Stage { get; set; } = StagePerson;

        /// <summary>
        /// Neutral control type (<c>text</c>, <c>textarea</c>, <c>select</c>,
        /// <c>checkbox</c>, <c>number</c>, <c>tel</c>, <c>email</c>, <c>date</c>, <c>url</c>).
        /// </summary>
        public string ControlType { get; set; } = "text";

        /// <summary>
        /// Neutral data type (<c>string</c>, <c>number</c>, <c>boolean</c>, <c>date</c>).
        /// </summary>
        public string DataType { get; set; } = "string";

        /// <summary>
        /// Display label for the field. Required for selects so the FE has something
        /// to show even before options are populated.
        /// </summary>
        public string? Label { get; set; }

        /// <summary>
        /// Whether the field is required.
        /// </summary>
        public bool Required { get; set; }

        /// <summary>
        /// How the submitted value should be wrapped when written into the iCIMS payload.
        /// One of <c>raw</c>, <c>listNode</c>, <c>boolean</c>, <c>number</c>, <c>constant</c>,
        /// <c>phone</c>, <c>link</c>.
        /// </summary>
        public string Wrap { get; set; } = WrapRaw;

        /// <summary>
        /// Required when <see cref="Wrap"/> is <c>constant</c> — value to emit regardless
        /// of submitted input.
        /// </summary>
        public string? ConstantValue { get; set; }

        /// <summary>
        /// Optional max length (text / textarea).
        /// </summary>
        public int? MaxLength { get; set; }

        /// <summary>
        /// Lookup data source key (for <see cref="ControlType"/> = <c>select</c>). Must
        /// resolve to an entry in <see cref="IcimsExtraFieldsConfig.Picklists"/> or
        /// <see cref="IcimsExtraFieldsConfig.StaticDataSources"/>. Mutually exclusive with
        /// <see cref="Options"/>.
        /// </summary>
        public string? DataSourceRef { get; set; }

        /// <summary>
        /// Inline static options for selects whose option set is small and stable
        /// (most demographic listnodes). Mutually exclusive with <see cref="DataSourceRef"/>.
        /// </summary>
        public List<IcimsExtraOptionDefinition> Options { get; set; } = new();

        /// <summary>
        /// Optional conditional visibility — show this field only when another field's
        /// submitted value satisfies the rule.
        /// </summary>
        public IcimsExtraVisibility? VisibleWhen { get; set; }

        public const string StagePerson = "person";
        public const string StageWorkflow = "workflow";
        public const string StageBoth = "both";

        public const string WrapRaw = "raw";
        public const string WrapListNode = "listNode";
        public const string WrapBoolean = "boolean";
        public const string WrapNumber = "number";
        public const string WrapConstant = "constant";
        public const string WrapPhone = "phone";
        public const string WrapLink = "link";
    }

    /// <summary>
    /// Conditional visibility rule for a field, expressed against another submitted field's value.
    /// </summary>
    public sealed class IcimsExtraVisibility
    {
        public required string FieldId { get; set; }

        /// <summary>
        /// Comparison operator. <c>equals</c>, <c>notEquals</c>, <c>in</c>, <c>notIn</c>,
        /// or <c>hasValue</c> (any non-empty value).
        /// </summary>
        public string Operator { get; set; } = "equals";

        public string? Value { get; set; }

        public List<string>? Values { get; set; }
    }
}
