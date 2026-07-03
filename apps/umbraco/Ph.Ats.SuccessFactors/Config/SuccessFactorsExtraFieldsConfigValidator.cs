using Microsoft.Extensions.Options;

namespace Ph.Ats.SuccessFactors.Config
{
    /// <summary>
    /// Startup validation for <see cref="SuccessFactorsExtraFieldsConfig"/>. Catches typos in
    /// stage / wrap values, dangling data source references, and duplicate field ids before they
    /// reach runtime form-build or submission code.
    /// </summary>
    public sealed class SuccessFactorsExtraFieldsConfigValidator : IValidateOptions<SuccessFactorsExtraFieldsConfig>
    {
        private const string Root = "PhCreative:" + SuccessFactorsExtraFieldsConfig.ConfigSectionName;

        private static readonly HashSet<string> AllowedStages = new(StringComparer.OrdinalIgnoreCase)
        {
            SuccessFactorsExtraFieldDefinition.StageCandidate,
            SuccessFactorsExtraFieldDefinition.StageJobApplication,
            SuccessFactorsExtraFieldDefinition.StageBoth
        };

        private static readonly HashSet<string> AllowedWraps = new(StringComparer.OrdinalIgnoreCase)
        {
            SuccessFactorsExtraFieldDefinition.WrapRaw,
            SuccessFactorsExtraFieldDefinition.WrapPicklist,
            SuccessFactorsExtraFieldDefinition.WrapReference,
            SuccessFactorsExtraFieldDefinition.WrapNavEntity,
            SuccessFactorsExtraFieldDefinition.WrapConstant,
            SuccessFactorsExtraFieldDefinition.WrapBoolean,
            SuccessFactorsExtraFieldDefinition.WrapNumber
        };

        private static readonly HashSet<string> AllowedParentValueSources = new(StringComparer.OrdinalIgnoreCase)
        {
            SuccessFactorsExtraPicklistDefinition.ParentValueSourceId,
            SuccessFactorsExtraPicklistDefinition.ParentValueSourceExternalCode
        };

        // Built-in data sources surfaced by SuccessFactorsApplicationFormBuilder.BuildDataSources.
        private static readonly HashSet<string> BuiltInDataSources = new(StringComparer.OrdinalIgnoreCase)
        {
            "countries", "salutations", "candidateSources", "regions", "educationDegrees", "educationMajors"
        };

        public ValidateOptionsResult Validate(string? name, SuccessFactorsExtraFieldsConfig o)
        {
            if (o.Sections.Count == 0 && o.Picklists.Count == 0 && o.StaticDataSources.Count == 0)
            {
                return ValidateOptionsResult.Success;
            }

            var errors = new List<string>();
            var fieldIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var sectionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var picklistKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var staticDataSourceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var picklist in o.Picklists)
            {
                if (string.IsNullOrWhiteSpace(picklist.DataSourceRef))
                {
                    errors.Add($"{Root}:Picklists entry is missing DataSourceRef.");
                    continue;
                }

                if (!picklistKeys.Add(picklist.DataSourceRef))
                {
                    errors.Add($"{Root}:Picklists has duplicate DataSourceRef '{picklist.DataSourceRef}'.");
                }

                if (string.IsNullOrWhiteSpace(picklist.PicklistId))
                {
                    errors.Add($"{Root}:Picklists['{picklist.DataSourceRef}'] is missing PicklistId.");
                }

                if (!AllowedParentValueSources.Contains(picklist.ParentValueSource))
                {
                    errors.Add($"{Root}:Picklists['{picklist.DataSourceRef}']:ParentValueSource '{picklist.ParentValueSource}' is invalid (allowed: id, externalCode).");
                }
            }

            foreach (var dataSource in o.StaticDataSources)
            {
                if (string.IsNullOrWhiteSpace(dataSource.DataSourceRef))
                {
                    errors.Add($"{Root}:StaticDataSources entry is missing DataSourceRef.");
                    continue;
                }

                if (!staticDataSourceKeys.Add(dataSource.DataSourceRef))
                {
                    errors.Add($"{Root}:StaticDataSources has duplicate DataSourceRef '{dataSource.DataSourceRef}'.");
                }

                if (picklistKeys.Contains(dataSource.DataSourceRef))
                {
                    errors.Add($"{Root}:StaticDataSources['{dataSource.DataSourceRef}'] conflicts with a Picklists entry using the same DataSourceRef.");
                }

                if (dataSource.Options.Count == 0)
                {
                    errors.Add($"{Root}:StaticDataSources['{dataSource.DataSourceRef}'] must declare at least one option.");
                }

                for (var i = 0; i < dataSource.Options.Count; i++)
                {
                    var option = dataSource.Options[i];
                    if (string.IsNullOrWhiteSpace(option.Value))
                    {
                        errors.Add($"{Root}:StaticDataSources['{dataSource.DataSourceRef}']:Options[{i}] is missing Value.");
                    }

                    if (string.IsNullOrWhiteSpace(option.Label))
                    {
                        errors.Add($"{Root}:StaticDataSources['{dataSource.DataSourceRef}']:Options[{i}] is missing Label.");
                    }
                }
            }

            for (var sectionIndex = 0; sectionIndex < o.Sections.Count; sectionIndex++)
            {
                var section = o.Sections[sectionIndex];

                if (string.IsNullOrWhiteSpace(section.Section))
                {
                    errors.Add($"{Root}:Sections[{sectionIndex}] is missing Section id.");
                    continue;
                }

                if (!sectionIds.Add(section.Section))
                {
                    errors.Add($"{Root}:Sections has duplicate Section id '{section.Section}'.");
                }

                var sectionPath = $"{Root}:Sections['{section.Section}']";

                foreach (var field in section.Fields)
                {
                    if (string.IsNullOrWhiteSpace(field.FieldId))
                    {
                        errors.Add($"{sectionPath}:Fields entry is missing FieldId.");
                        continue;
                    }

                    if (!fieldIds.Add(field.FieldId))
                    {
                        errors.Add($"{sectionPath}:Fields has duplicate FieldId '{field.FieldId}' (FieldIds must be unique across every Section).");
                    }

                    if (string.IsNullOrWhiteSpace(field.SapField))
                    {
                        errors.Add($"{sectionPath}:Fields['{field.FieldId}'] is missing SapField.");
                    }

                    if (!AllowedStages.Contains(field.Stage))
                    {
                        errors.Add($"{sectionPath}:Fields['{field.FieldId}']:Stage '{field.Stage}' is invalid (allowed: candidate, jobApplication, both).");
                    }

                    if (!AllowedWraps.Contains(field.Wrap))
                    {
                        errors.Add($"{sectionPath}:Fields['{field.FieldId}']:Wrap '{field.Wrap}' is invalid.");
                    }

                    if (string.Equals(field.Wrap, SuccessFactorsExtraFieldDefinition.WrapNavEntity, StringComparison.OrdinalIgnoreCase)
                        && string.IsNullOrWhiteSpace(field.NavEntityName))
                    {
                        errors.Add($"{sectionPath}:Fields['{field.FieldId}']:NavEntityName is required when Wrap=navEntity.");
                    }

                    if (string.Equals(field.Wrap, SuccessFactorsExtraFieldDefinition.WrapConstant, StringComparison.OrdinalIgnoreCase)
                        && field.ConstantValue is null)
                    {
                        errors.Add($"{sectionPath}:Fields['{field.FieldId}']:ConstantValue is required when Wrap=constant.");
                    }

                    if (!string.IsNullOrWhiteSpace(field.DataSourceRef)
                        && !BuiltInDataSources.Contains(field.DataSourceRef)
                        && !picklistKeys.Contains(field.DataSourceRef)
                        && !staticDataSourceKeys.Contains(field.DataSourceRef))
                    {
                        errors.Add($"{sectionPath}:Fields['{field.FieldId}']:DataSourceRef '{field.DataSourceRef}' does not match a built-in source, configured Picklists entry, or configured StaticDataSources entry.");
                    }
                }
            }

            return errors.Count > 0 ? ValidateOptionsResult.Fail(errors) : ValidateOptionsResult.Success;
        }
    }
}
