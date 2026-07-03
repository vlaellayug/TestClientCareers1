namespace Ph.Ats.SuccessFactors.Models
{
    public enum SapTemplateFieldKind
    {
        Key,
        NonNavigation,
        Navigation
    }

    /// <summary>
    /// Field as defined by a JobAppTemplate_* entity.
    /// This is the form/template view of the world.
    /// </summary>
    public record SapTemplateField(
        string Name,
        string Label,
        bool Required,
        string Type,
        bool IsPicklist,
        string? PicklistId,
        bool Viewable,
        SapTemplateFieldKind Kind
    )
    {
        public override string ToString() =>
            $"{Name}: {Label}, ({Type}) Picklist: {IsPicklist} {PicklistId}, Required: {Required}, Viewable: {Viewable}, Kind: {Kind}";
    }

    /// <summary>
    /// Field as defined by the JobApplication entity metadata.
    /// This is the API/write-contract view of the world.
    /// </summary>
    public record SapApplicationField(
        string Name,
        string Label,
        bool Required,
        string Type,
        bool IsPicklist,
        string? PicklistId,
        bool Insertable,
        bool Updatable,
        bool Upsertable,
        bool Viewable,
        bool Sensitive,
        string? FieldControl,
        SapTemplateFieldKind Kind
    )
    {
        public override string ToString() =>
            $"{Name}: {Label}, ({Type}) Insertable: {Insertable}, Updatable: {Updatable}, Upsertable: {Upsertable}, Required: {Required}, Viewable: {Viewable}, Picklist: {IsPicklist} {PicklistId}";
    }

    /// <summary>
    /// Final merged field for a specific template.
    /// Uses template for presence/requiredness and JobApplication for writability.
    /// </summary>
    /// <param name="Type">The SAP data type name for the field, for example string or long.</param>
    /// <param name="TemplateRequired">True when the field is marked as required on the apply template.</param>
    /// <param name="TemplateViewable">True when the field is marked as viewable on the apply template metadata.</param>
    /// <param name="ApplicationRequired">True when the underlying JobApplication entity metadata marks the field as required.</param>
    /// <param name="ApplicationInsertable">True when the JobApplication entity metadata indicates the field can be supplied during create/insert operations.</param>
    /// <param name="ApplicationUpdatable">True when the JobApplication entity metadata indicates the field can be changed in update operations.</param>
    /// <param name="ApplicationUpsertable">True when the JobApplication entity metadata indicates the field can participate in upsert operations.</param>
    /// <param name="ApplicationViewable">True when the JobApplication entity metadata indicates the field is viewable.</param>
    /// <param name="IsPicklist">True when the field resolves to a PicklistOption relationship or otherwise represents a picklist-backed field.</param>
    /// <param name="PicklistId">The picklist identifier when available from metadata; otherwise null.</param>
    /// <param name="Sensitive">True when the JobApplication metadata marks the field as sensitive.</param>
    /// <param name="FieldControl">The SAP field-control expression or permission path associated with the JobApplication field, when present.</param>
    /// <param name="TemplateKind">Indicates whether the field came from template key, non-navigation, or navigation properties.</param>
    /// <param name="ExistsInTemplate">True when the field exists on the specific apply template being evaluated.</param>
    /// <param name="ExistsInApplication">True when a matching field name was found in the JobApplication entity metadata.</param>
    public record CombinedApplyField(
        string Name,
        string Label,
        string Type,
        bool TemplateRequired,
        bool TemplateViewable,
        bool ApplicationRequired,
        bool ApplicationInsertable,
        bool ApplicationUpdatable,
        bool ApplicationUpsertable,
        bool ApplicationViewable,
        bool IsPicklist,
        string? PicklistId,
        bool Sensitive,
        string? FieldControl,
        SapTemplateFieldKind TemplateKind,
        bool ExistsInTemplate,
        bool ExistsInApplication
    )
    {
        /// <summary>
        /// Field is on the template and writable on create.
        /// </summary>
        public bool Creatable =>
            ExistsInTemplate &&
            ExistsInApplication &&
            ApplicationInsertable &&
            ApplicationViewable;

        /// <summary>
        /// Field is required by the template and writable on create.
        /// </summary>
        public bool CanCreate => TemplateRequired && Creatable;

        public override string ToString() =>
            $"{Name}: {Label}, ({Type}) " +
            $"TemplateRequired: {TemplateRequired}, " +
            $"ApplicationInsertable: {ApplicationInsertable}, " +
            $"ApplicationUpdatable: {ApplicationUpdatable}, " +
            $"ApplicationUpsertable: {ApplicationUpsertable}, " +
            $"Creatable: {Creatable}, CanCreate: {CanCreate}, " +
            $"Picklist: {IsPicklist} {PicklistId}";
    }

    /// <summary>
    /// Represents a field that exists in every apply template, along with aggregate status across templates.
    /// </summary>
    /// <summary>
    /// <param name="Name">The SAP field/property name shared across all templates.</param>
    /// <param name="Label">The display label for the field, typically taken from the first matching merged field.</param>
    /// <param name="Type">The SAP data type name for the field, for example string or long.</param>
    /// <param name="ExistsInAllTemplates">True when the field was found in every template included in the aggregation.</param>
    /// <param name="TemplateCount">The total number of templates evaluated when determining the core field set.</param>
    /// <param name="RequiredCount">The number of templates in which the field is marked as required by the template metadata.</param>
    /// <param name="CreatableCount">The number of templates in which the field is both present on the template and insertable/viewable in JobApplication metadata.</param>
    /// <param name="CanCreateCount">The number of templates in which the field is both required by the template and creatable in the JobApplication metadata.</param>
    /// <param name="AlwaysRequired">True when the field is required in every template.</param>
    /// <param name="EverRequired">True when the field is required in at least one template.</param>
    /// <param name="AlwaysCreatable">True when the field is creatable in every template.</param>
    /// <param name="EverCreatable">True when the field is creatable in at least one template.</param>
    /// <param name="AlwaysCanCreate">True when the field is both required and creatable in every template.</param>
    /// <param name="EverCanCreate">True when the field is both required and creatable in at least one template.</param>
    /// <param name="IsPicklist">True when the field is identified as a picklist-backed field in every matching template occurrence.</param>
    /// <param name="PicklistId">The first non-empty picklist identifier found for the field across templates, if available.</param>
    /// <param name="Sensitive">True when any matching JobApplication field metadata marks the field as sensitive.</param>
    /// <param name="ApplicationInsertable">True when the underlying JobApplication field is insertable for all matching template occurrences.</param>
    /// <param name="ApplicationUpdatable">True when the underlying JobApplication field is updatable for all matching template occurrences.</param>
    /// <param name="ApplicationUpsertable">True when the underlying JobApplication field is upsertable for all matching template occurrences.</param>
    /// <param name="ApplicationViewable">True when the underlying JobApplication field is viewable for all matching template occurrences.</param>
    public record CoreApplyField(
        string Name,
        string Label,
        string Type,
        bool ExistsInAllTemplates,
        int TemplateCount,
        int RequiredCount,
        int CreatableCount,
        int CanCreateCount,
        bool AlwaysRequired,
        bool EverRequired,
        bool AlwaysCreatable,
        bool EverCreatable,
        bool AlwaysCanCreate,
        bool EverCanCreate,
        bool IsPicklist,
        string? PicklistId,
        bool Sensitive,
        bool ApplicationInsertable,
        bool ApplicationUpdatable,
        bool ApplicationUpsertable,
        bool ApplicationViewable
    )
    {
        public override string ToString() =>
            $"{Name}: {Label}, Required {RequiredCount}/{TemplateCount}, " +
            $"Creatable {CreatableCount}/{TemplateCount}, " +
            $"CanCreate {CanCreateCount}/{TemplateCount}";
    }

    /// <summary>
    /// An application template and fields.
    /// </summary>
    public class ApplyTemplateDefinition
    {
        public ApplyTemplateDefinition(string templateName, List<SapTemplateField> fields)
        {
            TemplateName = templateName;
            TemplateFields = fields;
        }

        public string TemplateName { get; }

        public List<SapTemplateField> TemplateFields { get; }
    }
}