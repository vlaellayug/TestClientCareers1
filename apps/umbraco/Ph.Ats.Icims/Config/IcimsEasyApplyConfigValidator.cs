using Microsoft.Extensions.Options;

namespace Ph.Ats.Icims.Config
{
    /// <summary>
    /// Startup validation for <see cref="IcimsEasyApplyConfig"/>. Catches typos in
    /// stage / wrap / operator values, dangling data-source and field references,
    /// and duplicate keys before they reach runtime form-build or submission code.
    /// </summary>
    public sealed class IcimsEasyApplyConfigValidator : IValidateOptions<IcimsEasyApplyConfig>
    {
        private const string Root = "PhCreative:Icims:" + IcimsEasyApplyConfig.ConfigSectionName;

        private static readonly HashSet<string> AllowedStages = new(StringComparer.OrdinalIgnoreCase)
        {
            IcimsExtraFieldDefinition.StagePerson,
            IcimsExtraFieldDefinition.StageWorkflow,
            IcimsExtraFieldDefinition.StageBoth
        };

        private static readonly HashSet<string> AllowedWraps = new(StringComparer.OrdinalIgnoreCase)
        {
            IcimsExtraFieldDefinition.WrapRaw,
            IcimsExtraFieldDefinition.WrapListNode,
            IcimsExtraFieldDefinition.WrapBoolean,
            IcimsExtraFieldDefinition.WrapNumber,
            IcimsExtraFieldDefinition.WrapConstant,
            IcimsExtraFieldDefinition.WrapPhone,
            IcimsExtraFieldDefinition.WrapLink
        };

        private static readonly HashSet<string> AllowedOperators = new(StringComparer.OrdinalIgnoreCase)
        {
            "equals", "notEquals", "in", "notIn", "hasValue"
        };

        public ValidateOptionsResult Validate(string? name, IcimsEasyApplyConfig o)
        {
            ArgumentNullException.ThrowIfNull(o);

            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(o.CandidateFolderId))
            {
                errors.Add($"{Root}:CandidateFolderId is required.");
            }

            if (string.IsNullOrWhiteSpace(o.WorkflowStatusId))
            {
                errors.Add($"{Root}:WorkflowStatusId is required.");
            }

            if (o.ResumeMaxBytes <= 0)
            {
                errors.Add($"{Root}:ResumeMaxBytes must be greater than zero.");
            }

            var extras = o.ExtraFields;
            var fieldIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var picklistKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var staticDataSourceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var picklist in extras.Picklists)
            {
                if (string.IsNullOrWhiteSpace(picklist.DataSourceRef))
                {
                    errors.Add($"{Root}:ExtraFields:Picklists entry is missing DataSourceRef.");
                    continue;
                }

                if (!picklistKeys.Add(picklist.DataSourceRef))
                {
                    errors.Add($"{Root}:ExtraFields:Picklists has duplicate DataSourceRef '{picklist.DataSourceRef}'.");
                }

                if (string.IsNullOrWhiteSpace(picklist.ListNodeId))
                {
                    errors.Add($"{Root}:ExtraFields:Picklists['{picklist.DataSourceRef}']:ListNodeId is required.");
                }
            }

            foreach (var dataSource in extras.StaticDataSources)
            {
                if (string.IsNullOrWhiteSpace(dataSource.DataSourceRef))
                {
                    errors.Add($"{Root}:ExtraFields:StaticDataSources entry is missing DataSourceRef.");
                    continue;
                }

                if (!staticDataSourceKeys.Add(dataSource.DataSourceRef))
                {
                    errors.Add($"{Root}:ExtraFields:StaticDataSources has duplicate DataSourceRef '{dataSource.DataSourceRef}'.");
                }

                if (picklistKeys.Contains(dataSource.DataSourceRef))
                {
                    errors.Add($"{Root}:ExtraFields:StaticDataSources['{dataSource.DataSourceRef}'] conflicts with a Picklists entry of the same name.");
                }

                if (dataSource.Options.Count == 0)
                {
                    errors.Add($"{Root}:ExtraFields:StaticDataSources['{dataSource.DataSourceRef}'] must declare at least one option.");
                }
            }

            var sectionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var section in extras.Sections)
            {
                if (string.IsNullOrWhiteSpace(section.Section))
                {
                    errors.Add($"{Root}:ExtraFields:Sections entry is missing Section.");
                    continue;
                }

                if (!sectionIds.Add(section.Section))
                {
                    errors.Add($"{Root}:ExtraFields:Sections has duplicate Section '{section.Section}'.");
                }

                foreach (var predicate in section.Match)
                {
                    if (string.IsNullOrWhiteSpace(predicate.Attribute))
                    {
                        errors.Add($"{Root}:ExtraFields:Sections['{section.Section}']:Match entry is missing Attribute.");
                    }

                    if (!AllowedOperators.Contains(predicate.Operator))
                    {
                        errors.Add($"{Root}:ExtraFields:Sections['{section.Section}']:Match:Operator '{predicate.Operator}' is invalid.");
                    }
                }

                foreach (var field in section.Fields)
                {
                    var fieldRoot = $"{Root}:ExtraFields:Sections['{section.Section}']:Fields";

                    if (string.IsNullOrWhiteSpace(field.FieldId))
                    {
                        errors.Add($"{fieldRoot} entry is missing FieldId.");
                        continue;
                    }

                    if (!fieldIds.Add(field.FieldId))
                    {
                        errors.Add($"{fieldRoot} has duplicate FieldId '{field.FieldId}' (FieldId must be unique across all sections).");
                    }

                    if (string.IsNullOrWhiteSpace(field.IcimsField))
                    {
                        errors.Add($"{fieldRoot}['{field.FieldId}'] is missing IcimsField.");
                    }

                    if (!AllowedStages.Contains(field.Stage))
                    {
                        errors.Add($"{fieldRoot}['{field.FieldId}']:Stage '{field.Stage}' is invalid (allowed: person, workflow, both).");
                    }

                    if (!AllowedWraps.Contains(field.Wrap))
                    {
                        errors.Add($"{fieldRoot}['{field.FieldId}']:Wrap '{field.Wrap}' is invalid.");
                    }

                    if (string.Equals(field.Wrap, IcimsExtraFieldDefinition.WrapConstant, StringComparison.OrdinalIgnoreCase)
                        && field.ConstantValue is null)
                    {
                        errors.Add($"{fieldRoot}['{field.FieldId}']:ConstantValue is required when Wrap=constant.");
                    }

                    if (!string.IsNullOrWhiteSpace(field.DataSourceRef) && field.Options.Count > 0)
                    {
                        errors.Add($"{fieldRoot}['{field.FieldId}'] declares both DataSourceRef and inline Options — choose one.");
                    }

                    if (!string.IsNullOrWhiteSpace(field.DataSourceRef)
                        && !picklistKeys.Contains(field.DataSourceRef)
                        && !staticDataSourceKeys.Contains(field.DataSourceRef))
                    {
                        errors.Add($"{fieldRoot}['{field.FieldId}']:DataSourceRef '{field.DataSourceRef}' does not match any configured Picklists or StaticDataSources entry.");
                    }

                    if (field.VisibleWhen is not null)
                    {
                        if (string.IsNullOrWhiteSpace(field.VisibleWhen.FieldId))
                        {
                            errors.Add($"{fieldRoot}['{field.FieldId}']:VisibleWhen:FieldId is required.");
                        }
                        // Note: cross-section forward references are validated in a second
                        // pass below, once we've walked every section's fields.

                        if (!AllowedOperators.Contains(field.VisibleWhen.Operator))
                        {
                            errors.Add($"{fieldRoot}['{field.FieldId}']:VisibleWhen:Operator '{field.VisibleWhen.Operator}' is invalid.");
                        }
                    }
                }
            }

            // Second pass: now that every section's fields are catalogued, verify
            // VisibleWhen.FieldId references resolve to a real field somewhere in
            // the config. Forward and cross-section references are both fine.
            foreach (var section in extras.Sections)
            {
                foreach (var field in section.Fields)
                {
                    if (field.VisibleWhen is null
                        || string.IsNullOrWhiteSpace(field.VisibleWhen.FieldId)
                        || fieldIds.Contains(field.VisibleWhen.FieldId))
                    {
                        continue;
                    }

                    errors.Add($"{Root}:ExtraFields:Sections['{section.Section}']:Fields['{field.FieldId}']:VisibleWhen:FieldId '{field.VisibleWhen.FieldId}' is not defined in any section.");
                }
            }

            return errors.Count > 0 ? ValidateOptionsResult.Fail(errors) : ValidateOptionsResult.Success;
        }
    }
}
