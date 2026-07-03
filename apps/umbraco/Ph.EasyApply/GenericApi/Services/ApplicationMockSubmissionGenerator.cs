using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Configuration;

namespace Ph.EasyApply.GenericApi.Services
{
    /// <summary>
    /// Generates development-only mock application submission payloads from the generic application form contract.
    /// </summary>
    public sealed class ApplicationMockSubmissionGenerator : IApplicationMockSubmissionGenerator
    {
        private readonly IApplicationApiOrchestrator orchestrator;
        private readonly MockApplicationGeneratorConfig generatorConfig;
        private readonly ILogger<ApplicationMockSubmissionGenerator> logger;

        public ApplicationMockSubmissionGenerator(IApplicationApiOrchestrator orchestrator, IOptions<MockApplicationGeneratorConfig> config, ILogger<ApplicationMockSubmissionGenerator> logger)
        {
            this.orchestrator = orchestrator;
            generatorConfig = config.Value;
            this.logger = logger;
        }

        public async Task<ApplicationMockSubmissionResult> GenerateAsync(
            ApplicationFormResponse form,
            string? languageCode,
            MockApplicationFillMode fillMode,
            MockApplicationSubmissionOverrides? overrides,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(form);

            var warnings = new List<string>();
            var values = new List<ApplicationSubmissionValueDto>();
            var files = new List<ApplicationSubmissionFileDto>();
            var fieldValues = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            var lookupSourcesUsed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var generatedSections = new List<string>();
            var requiredFieldCount = 0;
            var generatedRequiredFieldCount = 0;
            var repeatableSectionCount = 0;
            var effectiveConfig = ResolveEffectiveConfig(form);

            // Build a whole-form generation plan over every non-repeatable field. Each field's
            // visibility-rule parents AND data-source query-param parents (cascading picklists)
            // are placed earlier in the plan, regardless of which section they live in.
            // Repeatable sections are processed separately afterwards — they emit as a single
            // atomic value and aren't part of inter-field dependencies.
            var nonRepeatablePlan = BuildWholeFormGenerationPlan(form);
            var sectionsWithGeneratedFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var sectionVisibilityCache = new Dictionary<string, bool?>(StringComparer.OrdinalIgnoreCase);

            // Pass 1: walk every non-repeatable field in topological order. Section visibility
            // is evaluated lazily on first hit and cached so we don't re-evaluate per field.
            foreach (var (section, field) in nonRepeatablePlan)
            {
                ct.ThrowIfCancellationRequested();

                if (!sectionVisibilityCache.TryGetValue(section.Id, out var sectionVisibility))
                {
                    sectionVisibility = EvaluateVisibility(section.Visibility, form.Features, fieldValues);
                    sectionVisibilityCache[section.Id] = sectionVisibility;

                    if (sectionVisibility == null)
                    {
                        warnings.Add($"Skipped section '{section.Id}' because its visibility could not be determined.");
                    }
                }

                if (sectionVisibility != true)
                {
                    continue;
                }

                if (!ShouldAttemptField(field, fillMode))
                {
                    if (field.Required)
                    {
                        requiredFieldCount++;
                    }

                    continue;
                }

                var fieldVisibility = EvaluateVisibility(field.Visibility, form.Features, fieldValues);
                if (fieldVisibility == false)
                {
                    if (field.Required)
                    {
                        requiredFieldCount++;
                    }

                    continue;
                }

                if (fieldVisibility == null)
                {
                    warnings.Add($"Skipped field '{field.Id}' because its visibility could not be determined.");

                    if (field.Required)
                    {
                        requiredFieldCount++;
                    }

                    continue;
                }

                requiredFieldCount += field.Required ? 1 : 0;

                var generatedField = await GenerateFieldAsync(
                    form,
                    section,
                    field,
                    languageCode,
                    fillMode,
                    fieldValues,
                    effectiveConfig,
                    overrides,
                    warnings,
                    lookupSourcesUsed,
                    ct);

                if (generatedField is null)
                {
                    continue;
                }

                sectionsWithGeneratedFields.Add(section.Id);

                if (generatedField.File != null)
                {
                    files.Add(generatedField.File);
                }
                else if (generatedField.Values.Count > 0)
                {
                    values.AddRange(generatedField.Values);
                    fieldValues[field.Id] = generatedField.GeneratedValue;
                    if (!string.IsNullOrWhiteSpace(field.Name))
                    {
                        fieldValues[field.Name] = generatedField.GeneratedValue;
                    }
                }
                else if (generatedField.Value != null)
                {
                    values.Add(generatedField.Value);
                    fieldValues[field.Id] = generatedField.GeneratedValue;
                    if (!string.IsNullOrWhiteSpace(field.Name))
                    {
                        fieldValues[field.Name] = generatedField.GeneratedValue;
                    }
                }

                if (field.Required)
                {
                    generatedRequiredFieldCount++;
                }
            }

            // Pass 2: handle repeatable sections in declaration order. By this point every
            // non-repeatable field has been generated, so repeatable visibility rules can
            // safely reference any non-repeatable field's value.
            foreach (var section in form.Sections)
            {
                ct.ThrowIfCancellationRequested();

                if (!section.GroupType.Equals("repeatable", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var sectionVisibility = EvaluateVisibility(section.Visibility, form.Features, fieldValues);
                if (sectionVisibility == false)
                {
                    continue;
                }

                if (sectionVisibility == null)
                {
                    warnings.Add($"Skipped section '{section.Id}' because its visibility could not be determined.");
                    continue;
                }

                repeatableSectionCount++;
                var generated = await GenerateRepeatableSectionAsync(
                    form,
                    section,
                    languageCode,
                    fillMode,
                    effectiveConfig,
                    warnings,
                    lookupSourcesUsed,
                    ct);

                if (generated is not null)
                {
                    values.Add(generated.Value);
                    fieldValues[generated.Value.FieldId] = generated.Value.Value;
                    sectionsWithGeneratedFields.Add(section.Id);

                    requiredFieldCount += generated.RequiredFieldCount;
                    generatedRequiredFieldCount += generated.GeneratedRequiredFieldCount;
                }
            }

            // Emit generatedSections in the form's declared section order so callers (and
            // assertion-based tests) get a deterministic, human-readable ordering.
            foreach (var section in form.Sections)
            {
                if (sectionsWithGeneratedFields.Contains(section.Id))
                {
                    generatedSections.Add(section.Id);
                }
            }

            var submission = new ApplicationSubmitRequest
            {
                FormId = form.FormId,
                JobId = form.Job.JobId,
                JobReference = form.Job.JobReference,
                Values = values,
                Files = files
            };

            return new ApplicationMockSubmissionResult
            {
                Provider = form.Provider,
                Locale = form.Locale,
                Submission = submission,
                Warnings = warnings,
                Summary = new ApplicationMockSubmissionSummary
                {
                    SectionCount = form.Sections.Count,
                    RepeatableSectionCount = repeatableSectionCount,
                    GeneratedValueCount = values.Count,
                    GeneratedFileCount = files.Count,
                    RequiredFieldCount = requiredFieldCount,
                    GeneratedRequiredFieldCount = generatedRequiredFieldCount,
                    LookupSourcesUsed = lookupSourcesUsed.ToList(),
                    GeneratedSectionIds = generatedSections
                }
            };
        }

        private async Task<RepeatableSectionGeneration?> GenerateRepeatableSectionAsync(
            ApplicationFormResponse form,
            ApplicationSectionDto section,
            string? languageCode,
            MockApplicationFillMode fillMode,
            MockApplicationValueConfig effectiveConfig,
            List<string> warnings,
            HashSet<string> lookupSourcesUsed,
            CancellationToken ct)
        {
            var entryCount = GetRepeatableEntryCount(section, fillMode);
            if (entryCount <= 0)
            {
                return null;
            }

            var entries = new List<Dictionary<string, object?>>();
            var requiredFieldCount = 0;
            var generatedRequiredFieldCount = 0;

            for (var index = 0; index < entryCount; index++)
            {
                var fields = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                var repeatableValues = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

                foreach (var field in section.Elements)
                {
                    if (!ShouldAttemptRepeatableField(section, field, fillMode))
                    {
                        if (field.Required && ShouldCountRepeatableField(section, fillMode))
                        {
                            requiredFieldCount++;
                        }

                        continue;
                    }

                    if (field.Required && ShouldCountRepeatableField(section, fillMode))
                    {
                        requiredFieldCount++;
                    }

                    var generated = await GenerateRepeatableFieldValueAsync(
                        form,
                        section,
                        field,
                        languageCode,
                        fillMode,
                        repeatableValues,
                        index,
                        effectiveConfig,
                        warnings,
                        lookupSourcesUsed,
                        ct);

                    if (generated == null)
                    {
                        continue;
                    }

                    fields[field.Name] = generated;
                    repeatableValues[field.Id] = generated;

                    if (field.Required && ShouldCountRepeatableField(section, fillMode))
                    {
                        generatedRequiredFieldCount++;
                    }
                }

                if (fields.Count > 0)
                {
                    entries.Add(fields);
                }
            }

            if (entries.Count == 0)
            {
                return null;
            }

            return new RepeatableSectionGeneration
            {
                Value = new ApplicationSubmissionValueDto
                {
                    FieldId = section.Id,
                    Name = section.Id,
                    Value = entries
                },
                RequiredFieldCount = requiredFieldCount,
                GeneratedRequiredFieldCount = generatedRequiredFieldCount
            };
        }

        private async Task<GeneratedField?> GenerateFieldAsync(
            ApplicationFormResponse form,
            ApplicationSectionDto section,
            ApplicationFieldDto field,
            string? languageCode,
            MockApplicationFillMode fillMode,
            IReadOnlyDictionary<string, object?> fieldValues,
            MockApplicationValueConfig effectiveConfig,
            MockApplicationSubmissionOverrides? overrides,
            List<string> warnings,
            HashSet<string> lookupSourcesUsed,
            CancellationToken ct)
        {
            if (field.ControlType.Equals("file", StringComparison.OrdinalIgnoreCase))
            {
                var file = ResolveFile(field, fillMode, effectiveConfig, overrides);
                if (file == null)
                {
                    if (field.Required)
                    {
                        throw new InvalidOperationException($"A default CV is required to generate file field '{field.Id}'.");
                    }

                    warnings.Add($"Skipped optional file field '{field.Id}' because no default file content was configured.");
                    return null;
                }

                return new GeneratedField { File = file };
            }

            if (IsLocationField(field))
            {
                return GenerateLocationField(field, effectiveConfig);
            }

            if (IsEducationHistoryField(field))
            {
                return GenerateEducationHistoryField(field, effectiveConfig);
            }

            var value = await ResolveValueAsync(form, section, field, languageCode, fillMode, fieldValues, 0, effectiveConfig, warnings, lookupSourcesUsed, ct);
            if (value == null)
            {
                if (field.Required)
                {
                    warnings.Add($"Required field '{field.Id}' could not be populated.");
                }

                return null;
            }

            return new GeneratedField
            {
                GeneratedValue = value,
                Value = new ApplicationSubmissionValueDto
                {
                    FieldId = field.Id,
                    Name = field.Name,
                    Value = value,
                    QuestionMetadata = field.QuestionMetadata
                }
            };
        }

        private async Task<object?> GenerateRepeatableFieldValueAsync(
            ApplicationFormResponse form,
            ApplicationSectionDto section,
            ApplicationFieldDto field,
            string? languageCode,
            MockApplicationFillMode fillMode,
            IReadOnlyDictionary<string, object?> fieldValues,
            int entryIndex,
            MockApplicationValueConfig effectiveConfig,
            List<string> warnings,
            HashSet<string> lookupSourcesUsed,
            CancellationToken ct)
        {
            if (field.ControlType.Equals("file", StringComparison.OrdinalIgnoreCase))
            {
                warnings.Add($"Skipped repeatable file field '{field.Id}' because repeatable file generation is not supported.");
                return null;
            }

            return await ResolveValueAsync(form, section, field, languageCode, fillMode, fieldValues, entryIndex, effectiveConfig, warnings, lookupSourcesUsed, ct);
        }

        private async Task<object?> ResolveValueAsync(
            ApplicationFormResponse form,
            ApplicationSectionDto section,
            ApplicationFieldDto field,
            string? languageCode,
            MockApplicationFillMode fillMode,
            IReadOnlyDictionary<string, object?> fieldValues,
            int entryIndex,
            MockApplicationValueConfig effectiveConfig,
            List<string> warnings,
            HashSet<string> lookupSourcesUsed,
            CancellationToken ct)
        {
            if (TryResolveConfiguredFieldValue(field, effectiveConfig, out var configuredValue))
            {
                return configuredValue;
            }

            if (field.DefaultValue != null)
            {
                return NormalizeDefaultValue(field);
            }

            if (field.ControlType.Equals("hidden", StringComparison.OrdinalIgnoreCase)
                && field.UiHints?.FallbackValue is { } fallback)
            {
                return fallback;
            }

            if (field.DataSourceRef != null)
            {
                var lookupValue = await ResolveLookupValueAsync(form, field, languageCode, fillMode, fieldValues, effectiveConfig, warnings, lookupSourcesUsed, ct);
                if (lookupValue != null)
                {
                    return lookupValue;
                }

                if (generatorConfig.RequireLookupValueForSelectFields && IsSelectLikeControl(field))
                {
                    warnings.Add($"Skipped lookup field '{field.Id}' because no option value could be resolved.");
                    return null;
                }
            }

            if (field.Options.Count > 0)
            {
                return SelectOptionValue(form, field, fillMode);
            }

            var typedValue = ResolveTypedValue(section, field, entryIndex, effectiveConfig);
            if (typedValue != null)
            {
                return typedValue;
            }

            return field.ControlType.ToLowerInvariant() switch
            {
                "checkbox" => ResolveCheckboxValue(section, field),
                "checkboxgroup" => ResolveCheckboxGroupValue(form, field, fillMode),
                "radio" => SelectOptionValue(form, field, fillMode),
                "dropdown" => SelectOptionValue(form, field, fillMode),
                "date" => ResolveDateValue(section, field, entryIndex, effectiveConfig),
                "email" => effectiveConfig.EmailAddress ?? string.Empty,
                "tel" => effectiveConfig.PhoneNumber ?? string.Empty,
                "url" => ResolveUrlValue(field, effectiveConfig),
                _ => ResolveStringValue(section, field, entryIndex, effectiveConfig)
            };
        }

        private object? ResolveTypedValue(ApplicationSectionDto section, ApplicationFieldDto field, int entryIndex, MockApplicationValueConfig effectiveConfig)
        {
            var dataType = field.DataType.Trim();
            var questionType = field.QuestionMetadata?.QuestionType?.Trim();

            if (dataType.Equals("boolean", StringComparison.OrdinalIgnoreCase)
                || IsBooleanQuestionType(questionType))
            {
                return ResolveCheckboxValue(section, field);
            }

            if (dataType.Equals("number", StringComparison.OrdinalIgnoreCase)
                || dataType.Equals("numeric", StringComparison.OrdinalIgnoreCase)
                || dataType.Equals("int", StringComparison.OrdinalIgnoreCase)
                || dataType.Equals("integer", StringComparison.OrdinalIgnoreCase)
                || dataType.Equals("decimal", StringComparison.OrdinalIgnoreCase)
                || IsNumericQuestionType(questionType))
            {
                return ResolveNumericValue(field, entryIndex, effectiveConfig);
            }

            if (dataType.Equals("date", StringComparison.OrdinalIgnoreCase)
                || IsDateQuestionType(questionType))
            {
                return ResolveDateValue(section, field, entryIndex, effectiveConfig);
            }

            if (IsUrlQuestionType(questionType))
            {
                return ResolveUrlValue(field, effectiveConfig);
            }

            return null;
        }

        private async Task<object?> ResolveLookupValueAsync(
            ApplicationFormResponse form,
            ApplicationFieldDto field,
            string? languageCode,
            MockApplicationFillMode fillMode,
            IReadOnlyDictionary<string, object?> fieldValues,
            MockApplicationValueConfig effectiveConfig,
            List<string> warnings,
            HashSet<string> lookupSourcesUsed,
            CancellationToken ct)
        {
            if (field.DataSourceRef == null || !form.DataSources.TryGetValue(field.DataSourceRef, out var dataSource))
            {
                return null;
            }

            if (dataSource.Options.Count > 0)
            {
                lookupSourcesUsed.Add(field.DataSourceRef);
                return SelectOptionValue(form, field with { Options = dataSource.Options }, fillMode);
            }

            if (!dataSource.SourceMode.Equals("lookup", StringComparison.OrdinalIgnoreCase)
                && !dataSource.SourceMode.Equals("list", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var queryParam in dataSource.Transport?.QueryParams ?? [])
            {
                if (queryParam.Source.Equals("field", StringComparison.OrdinalIgnoreCase))
                {
                    // Cascading picklist: child needs the parent's value to query SAP. If the
                    // parent wasn't generated (e.g. not in Required mode, or the parent itself
                    // was skipped) calling the lookup with a blank parent always returns an
                    // empty list. Skip the lookup and emit one clean warning instead.
                    var parentValue = !string.IsNullOrWhiteSpace(queryParam.FieldId)
                        && fieldValues.TryGetValue(queryParam.FieldId, out var raw)
                        ? ToSingleString(raw)
                        : null;

                    if (string.IsNullOrWhiteSpace(parentValue))
                    {
                        warnings.Add($"Skipped cascading lookup '{field.DataSourceRef}' for field '{field.Id}' because parent field '{queryParam.FieldId}' has no value.");
                        return null;
                    }

                    parameters[queryParam.Name] = parentValue;
                    continue;
                }

                if (queryParam.Source.Equals("context", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(queryParam.ContextKey))
                {
                    parameters[queryParam.Name] = ResolveContextValue(form, queryParam.ContextKey);
                }
            }

            try
            {
                var response = await orchestrator.ResolveLookupAsync(
                    field.DataSourceRef,
                    new ApplicationLookupRequest
                    {
                        JobId = form.Job.JobId,
                        SearchTerm = ShouldProvideSearchTerm(dataSource) ? effectiveConfig.SearchTerm : null,
                        Parameters = parameters
                    },
                    languageCode,
                    ct);

                lookupSourcesUsed.Add(field.DataSourceRef);

                if (response.Options.Count == 0)
                {
                    warnings.Add($"Lookup '{field.DataSourceRef}' returned no options for field '{field.Id}'.");
                    return null;
                }

                return SelectOptionValue(form, field with { Options = response.Options }, fillMode);
            }
            catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or ArgumentException or KeyNotFoundException)
            {
                warnings.Add($"Lookup '{field.DataSourceRef}' failed for field '{field.Id}': {ex.Message}");
                logger.LogDebug(ex, "Lookup {LookupSource} failed while generating mock payload for field {FieldId}.", field.DataSourceRef, field.Id);
                return null;
            }
        }

        private static bool ShouldProvideSearchTerm(ApplicationDataSourceDto dataSource)
        {
            return dataSource.Search?.MinChars > 0;
        }

        private static bool IsSelectLikeControl(ApplicationFieldDto field)
        {
            var controlType = field.ControlType.Trim();

            return controlType.Equals("select", StringComparison.OrdinalIgnoreCase)
                || controlType.Equals("dropdown", StringComparison.OrdinalIgnoreCase)
                || controlType.Equals("radio", StringComparison.OrdinalIgnoreCase)
                || controlType.Equals("checkboxGroup", StringComparison.OrdinalIgnoreCase)
                || field.DataType.Equals("string[]", StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryResolveConfiguredFieldValue(ApplicationFieldDto field, MockApplicationValueConfig effectiveConfig, out string value)
        {
            if (effectiveConfig.FieldValues.TryGetValue(field.Id, out value!)
                || effectiveConfig.FieldValues.TryGetValue(field.Name, out value!))
            {
                return true;
            }

            value = string.Empty;
            return false;
        }

        private static string? ResolveContextValue(ApplicationFormResponse form, string contextKey)
        {
            return contextKey.ToLowerInvariant() switch
            {
                "jobid" => form.Job.JobId,
                "jobreference" => form.Job.JobReference,
                "provider" => form.Provider,
                "locale" => form.Locale,
                _ => null
            };
        }

        private ApplicationSubmissionFileDto? ResolveFile(
            ApplicationFieldDto field,
            MockApplicationFillMode fillMode,
            MockApplicationValueConfig effectiveConfig,
            MockApplicationSubmissionOverrides? overrides)
        {
            if (!ShouldAttachFile(field, fillMode))
            {
                return null;
            }

            var base64 = !string.IsNullOrWhiteSpace(overrides?.CvBase64) ? overrides.CvBase64 : effectiveConfig.CvBase64;
            var fileName = !string.IsNullOrWhiteSpace(overrides?.CvFileName) ? overrides.CvFileName : effectiveConfig.CvFileName;
            var contentType = !string.IsNullOrWhiteSpace(overrides?.CvContentType) ? overrides.CvContentType : effectiveConfig.CvContentType;

            if (string.IsNullOrWhiteSpace(base64) || string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(contentType))
            {
                return null;
            }

            return new ApplicationSubmissionFileDto
            {
                FieldId = field.Id,
                Name = field.Name,
                FileName = fileName,
                ContentType = contentType,
                Base64 = base64
            };
        }

        private static bool ShouldAttachFile(ApplicationFieldDto field, MockApplicationFillMode fillMode)
        {
            var normalized = $"{field.Id} {field.Name} {field.Label}".ToLowerInvariant();
            var isResume = normalized.Contains("resume") || normalized.Contains("cv");
            var isCoverLetter = normalized.Contains("cover");

            if (isResume)
            {
                return true;
            }

            if (isCoverLetter)
            {
                return fillMode == MockApplicationFillMode.All || field.Required;
            }

            return fillMode == MockApplicationFillMode.All || field.Required;
        }

        private static bool ShouldAttemptField(ApplicationFieldDto field, MockApplicationFillMode fillMode)
        {
            if (fillMode == MockApplicationFillMode.All)
            {
                return true;
            }

            if (field.Required || field.DefaultValue != null)
            {
                return true;
            }

            return field.ControlType.Equals("hidden", StringComparison.OrdinalIgnoreCase)
                || field.FieldCategory.Equals("system", StringComparison.OrdinalIgnoreCase);
        }

        private static bool ShouldAttemptRepeatableField(ApplicationSectionDto section, ApplicationFieldDto field, MockApplicationFillMode fillMode)
        {
            if (fillMode == MockApplicationFillMode.All)
            {
                return true;
            }

            if (section.Step?.Optional == false || section.RepeatableConfig?.AtLeastOneRequired == true)
            {
                return field.Required || field.DefaultValue != null || field.ControlType.Equals("hidden", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        private static bool ShouldCountRepeatableField(ApplicationSectionDto section, MockApplicationFillMode fillMode)
        {
            return fillMode == MockApplicationFillMode.All
                || section.Step?.Optional == false
                || section.RepeatableConfig?.AtLeastOneRequired == true;
        }

        private static int GetRepeatableEntryCount(ApplicationSectionDto section, MockApplicationFillMode fillMode)
        {
            if (fillMode == MockApplicationFillMode.All)
            {
                return 1;
            }

            if (section.RepeatableConfig?.AtLeastOneRequired == true)
            {
                return Math.Max(section.RepeatableConfig.MinEntries, 1);
            }

            if (section.Step?.Optional == false)
            {
                return Math.Max(section.RepeatableConfig?.MinEntries ?? 0, 1);
            }

            return section.RepeatableConfig?.MinEntries ?? 0;
        }

        private static object SelectOptionValue(ApplicationFormResponse form, ApplicationFieldDto field, MockApplicationFillMode fillMode)
        {
            if (field.Options.Count == 0)
            {
                return field.DataType.Equals("string[]", StringComparison.OrdinalIgnoreCase) ? Array.Empty<string>() : string.Empty;
            }

            var index = fillMode == MockApplicationFillMode.Required
                ? 0
                : GetStableIndex(form.Job.JobId, form.FormId, field.Id, field.Options.Count);

            if (field.DataType.Equals("string[]", StringComparison.OrdinalIgnoreCase)
                || field.ControlType.Equals("checkboxGroup", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { field.Options[index].Value };
            }

            return field.Options[index].Value;
        }

        private static int GetStableIndex(string jobId, string formId, string fieldId, int count)
        {
            if (count <= 1)
            {
                return 0;
            }

            var input = $"{jobId}|{formId}|{fieldId}";
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            var value = BitConverter.ToUInt32(bytes, 0);
            return (int)(value % count);
        }

        private static object NormalizeDefaultValue(ApplicationFieldDto field)
        {
            if (field.DefaultValue is JsonElement json)
            {
                return json.ValueKind switch
                {
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    JsonValueKind.Array => json.EnumerateArray().Select(x => x.ToString()).ToArray(),
                    JsonValueKind.Number => json.ToString(),
                    JsonValueKind.String => json.GetString() ?? string.Empty,
                    _ => json.ToString()
                };
            }

            return field.DefaultValue!;
        }

        private string ResolveStringValue(ApplicationSectionDto section, ApplicationFieldDto field, int entryIndex, MockApplicationValueConfig effectiveConfig)
        {
            var normalized = $"{field.Name} {field.Id} {field.Label}".ToLowerInvariant();

            if (field.Name.Equals("_systemfield_name", StringComparison.OrdinalIgnoreCase)
                || field.Id.Equals("_systemfield_name", StringComparison.OrdinalIgnoreCase))
            {
                return "Test Candidate";
            }

            if (normalized.Contains("first"))
            {
                return effectiveConfig.FirstName ?? string.Empty;
            }

            if (normalized.Contains("last"))
            {
                return effectiveConfig.LastName ?? string.Empty;
            }

            if (normalized.Contains("email"))
            {
                return effectiveConfig.EmailAddress ?? string.Empty;
            }

            if (normalized.Contains("phone"))
            {
                return effectiveConfig.PhoneNumber ?? string.Empty;
            }

            if (normalized.Contains("linkedin"))
            {
                return effectiveConfig.LinkedInUrl ?? string.Empty;
            }

            if (normalized.Contains("website") || normalized.Contains("portfolio"))
            {
                return effectiveConfig.WebsiteUrl ?? string.Empty;
            }

            if (normalized.Contains("address"))
            {
                return effectiveConfig.AddressLine1 ?? string.Empty;
            }

            if (normalized.Contains("city"))
            {
                return effectiveConfig.City ?? string.Empty;
            }

            if (normalized.Contains("postcode") || normalized.Contains("postal") || normalized.Contains("zip"))
            {
                return effectiveConfig.PostCode ?? string.Empty;
            }

            if (normalized.Contains("country"))
            {
                return effectiveConfig.CountryCode ?? string.Empty;
            }

            if (normalized.Contains("region") || normalized.Contains("state"))
            {
                return effectiveConfig.RegionCode ?? string.Empty;
            }

            if (normalized.Contains("company"))
            {
                return $"{effectiveConfig.CompanyName ?? string.Empty} {entryIndex + 1}".Trim();
            }

            if (normalized.Contains("title") || normalized.Contains("job title"))
            {
                return $"{effectiveConfig.JobTitle ?? string.Empty} {entryIndex + 1}".Trim();
            }

            if (normalized.Contains("school"))
            {
                return effectiveConfig.SchoolName ?? string.Empty;
            }

            if (normalized.Contains("degree"))
            {
                return effectiveConfig.DegreeName ?? string.Empty;
            }

            if (normalized.Contains("discipline") || normalized.Contains("field of study"))
            {
                return effectiveConfig.DisciplineName ?? string.Empty;
            }

            if (normalized.Contains("cover"))
            {
                return effectiveConfig.CoverLetterTextValue ?? string.Empty;
            }

            if (section.Id.Equals("workExperience", StringComparison.OrdinalIgnoreCase))
            {
                return $"{effectiveConfig.GenericTextValue ?? string.Empty} {entryIndex + 1}".Trim();
            }

            return effectiveConfig.GenericTextValue ?? string.Empty;
        }

        private static bool IsNumericQuestionType(string? questionType)
        {
            return !string.IsNullOrWhiteSpace(questionType)
                && (questionType.Equals("NUMERIC", StringComparison.OrdinalIgnoreCase)
                    || questionType.Equals("NUMBER", StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsBooleanQuestionType(string? questionType)
        {
            return !string.IsNullOrWhiteSpace(questionType)
                && (questionType.Equals("BOOLEAN", StringComparison.OrdinalIgnoreCase)
                    || questionType.Equals("YES_NO", StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsDateQuestionType(string? questionType)
        {
            return !string.IsNullOrWhiteSpace(questionType)
                && questionType.Equals("DATE", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsUrlQuestionType(string? questionType)
        {
            return !string.IsNullOrWhiteSpace(questionType)
                && questionType.Equals("URL", StringComparison.OrdinalIgnoreCase);
        }

        private object ResolveNumericValue(ApplicationFieldDto field, int entryIndex, MockApplicationValueConfig effectiveConfig)
        {
            var normalized = $"{field.Name} {field.Id} {field.Label}".ToLowerInvariant();

            if (normalized.Contains("phone"))
            {
                return effectiveConfig.PhoneNumber ?? string.Empty;
            }

            if (normalized.Contains("grade") || normalized.Contains("score"))
            {
                return "3.8";
            }

            if (normalized.Contains("year"))
            {
                return (DateTime.UtcNow.Year - Math.Min(entryIndex, 5)).ToString(CultureInfo.InvariantCulture);
            }

            return (entryIndex + 1).ToString(CultureInfo.InvariantCulture);
        }

        private string ResolveUrlValue(ApplicationFieldDto field, MockApplicationValueConfig effectiveConfig)
        {
            var normalized = $"{field.Name} {field.Id} {field.Label}".ToLowerInvariant();
            return normalized.Contains("linkedin")
                ? effectiveConfig.LinkedInUrl ?? string.Empty
                : effectiveConfig.WebsiteUrl ?? string.Empty;
        }

        private string ResolveDateValue(ApplicationSectionDto section, ApplicationFieldDto field, int entryIndex, MockApplicationValueConfig effectiveConfig)
        {
            var normalized = $"{field.Name} {field.Id} {field.Label}".ToLowerInvariant();

            if (section.Id.Equals("workExperience", StringComparison.OrdinalIgnoreCase)
                || section.Id.Equals("educationExperience", StringComparison.OrdinalIgnoreCase))
            {
                return NormalizeDateValue(normalized.Contains("end")
                    ? effectiveConfig.EndDate
                    : effectiveConfig.StartDate);
            }

            return NormalizeDateValue(normalized.Contains("end")
                ? effectiveConfig.EndDate
                : effectiveConfig.StartDate);
        }

        private static string NormalizeDateValue(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var exactDate))
            {
                return exactDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            if (DateOnly.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var monthDate))
            {
                return monthDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            return value;
        }

        private MockApplicationValueConfig ResolveEffectiveConfig(ApplicationFormResponse form)
        {
            ArgumentNullException.ThrowIfNull(form);

            var provider = ResolveProviderName(form.Provider);
            var defaults = generatorConfig.Resolve(provider, countryCode: null);
            var countryCode = defaults.CountryCode;

            return generatorConfig.Resolve(provider, countryCode);
        }

        private static string? ResolveProviderName(string? provider)
        {
            if (string.IsNullOrWhiteSpace(provider))
            {
                return null;
            }

            if (Enum.TryParse<ApplicationFormProvider>(provider, ignoreCase: true, out var parsed)
                && parsed != ApplicationFormProvider.None)
            {
                return parsed.ToString();
            }

            return provider;
        }

        private static bool ResolveCheckboxValue(ApplicationSectionDto section, ApplicationFieldDto field)
        {
            var normalized = $"{section.Id} {field.Name} {field.Id} {field.Label}".ToLowerInvariant();

            if (normalized.Contains("current"))
            {
                return false;
            }

            if (normalized.Contains("consent") || normalized.Contains("agree") || normalized.Contains("gdpr"))
            {
                return true;
            }

            return field.Required;
        }

        private static object ResolveCheckboxGroupValue(ApplicationFormResponse form, ApplicationFieldDto field, MockApplicationFillMode fillMode)
        {
            if (field.Options.Count > 0)
            {
                return SelectOptionValue(form, field, fillMode);
            }

            return Array.Empty<string>();
        }

        /// <summary>
        /// Computes a whole-form generation plan: a flat list of <c>(section, field)</c> pairs
        /// covering every non-repeatable section's elements, ordered so each field's
        /// visibility-rule parents AND data-source query-param parents (cascading picklists)
        /// appear earlier in the list — regardless of which section they live in.
        /// Repeatable sections are excluded; they emit as a single atomic value and are handled
        /// in a separate pass after this plan has been generated. Cycles fall back to
        /// declaration order; the visibility evaluator / cascade guard then surfaces the
        /// appropriate warning.
        /// </summary>
        private static List<(ApplicationSectionDto Section, ApplicationFieldDto Field)> BuildWholeFormGenerationPlan(ApplicationFormResponse form)
        {
            var fields = new List<(ApplicationSectionDto Section, ApplicationFieldDto Field)>();
            foreach (var section in form.Sections)
            {
                if (section.GroupType.Equals("repeatable", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foreach (var element in section.Elements)
                {
                    fields.Add((section, element));
                }
            }

            if (fields.Count == 0)
            {
                return fields;
            }

            // Map any Id / Name -> the first occurrence's index. Field.Id is the canonical key
            // used elsewhere in the generator, but visibility / data-source params sometimes
            // reference the field by Name, so we register both.
            var indexByKey = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < fields.Count; i++)
            {
                var (_, field) = fields[i];
                if (!string.IsNullOrWhiteSpace(field.Id) && !indexByKey.ContainsKey(field.Id))
                {
                    indexByKey[field.Id] = i;
                }
                if (!string.IsNullOrWhiteSpace(field.Name) && !indexByKey.ContainsKey(field.Name))
                {
                    indexByKey[field.Name] = i;
                }
            }

            // Collect every dependency edge: visibility-rule referenced fields plus data-source
            // query-param referenced fields. The latter is the cascading-picklist case.
            var dependencies = new List<HashSet<int>>(fields.Count);
            for (var i = 0; i < fields.Count; i++)
            {
                var (_, field) = fields[i];
                var deps = new HashSet<int>();

                foreach (var refId in ExtractDependencyFieldIds(field.Visibility))
                {
                    if (indexByKey.TryGetValue(refId, out var depIndex) && depIndex != i)
                    {
                        deps.Add(depIndex);
                    }
                }

                foreach (var refId in ExtractDataSourceDependencyFieldIds(field, form.DataSources))
                {
                    if (indexByKey.TryGetValue(refId, out var depIndex) && depIndex != i)
                    {
                        deps.Add(depIndex);
                    }
                }

                dependencies.Add(deps);
            }

            var visited = new bool[fields.Count];
            var inProgress = new bool[fields.Count];
            var ordered = new List<(ApplicationSectionDto Section, ApplicationFieldDto Field)>(fields.Count);

            void Visit(int i)
            {
                if (visited[i] || inProgress[i])
                {
                    // Already emitted, or a dependency cycle — leave the cycle to declaration order.
                    return;
                }

                inProgress[i] = true;
                foreach (var depIndex in dependencies[i])
                {
                    Visit(depIndex);
                }
                inProgress[i] = false;
                visited[i] = true;
                ordered.Add(fields[i]);
            }

            for (var i = 0; i < fields.Count; i++)
            {
                Visit(i);
            }

            return ordered;
        }

        private static IEnumerable<string> ExtractDependencyFieldIds(ApplicationVisibilityDto? visibility)
        {
            if (visibility == null)
            {
                yield break;
            }

            foreach (var rule in visibility.All)
            {
                if (!string.IsNullOrWhiteSpace(rule.FieldId)
                    && (rule.Type.Equals("fieldValue", StringComparison.OrdinalIgnoreCase)
                        || rule.Type.Equals("fieldHasAnyValue", StringComparison.OrdinalIgnoreCase)))
                {
                    yield return rule.FieldId!;
                }
            }

            foreach (var rule in visibility.Any)
            {
                if (!string.IsNullOrWhiteSpace(rule.FieldId)
                    && (rule.Type.Equals("fieldValue", StringComparison.OrdinalIgnoreCase)
                        || rule.Type.Equals("fieldHasAnyValue", StringComparison.OrdinalIgnoreCase)))
                {
                    yield return rule.FieldId!;
                }
            }
        }

        /// <summary>
        /// Returns the field ids that <paramref name="field"/>'s data source depends on via
        /// <c>Transport.QueryParams</c> with <c>Source = "field"</c>. This is the cascading
        /// picklist case (e.g. <c>candidateCounty</c> depends on <c>areaOfUK</c>); without
        /// this dep edge the child would call its lookup before the parent has a value and
        /// the SAP picklist would return an empty list.
        /// </summary>
        private static IEnumerable<string> ExtractDataSourceDependencyFieldIds(
            ApplicationFieldDto field,
            IReadOnlyDictionary<string, ApplicationDataSourceDto> dataSources)
        {
            if (string.IsNullOrWhiteSpace(field.DataSourceRef)
                || !dataSources.TryGetValue(field.DataSourceRef, out var dataSource)
                || dataSource.Transport?.QueryParams is not { Count: > 0 } queryParams)
            {
                yield break;
            }

            foreach (var queryParam in queryParams)
            {
                if (queryParam.Source.Equals("field", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(queryParam.FieldId))
                {
                    yield return queryParam.FieldId!;
                }
            }
        }

        private static bool? EvaluateVisibility(
            ApplicationVisibilityDto? visibility,
            IReadOnlyDictionary<string, bool> features,
            IReadOnlyDictionary<string, object?> fieldValues)
        {
            if (visibility == null)
            {
                return true;
            }

            var allResult = EvaluateRuleGroup(visibility.All, features, fieldValues, requireAll: true);
            if (allResult == false)
            {
                return false;
            }

            var anyRules = visibility.Any;
            if (anyRules.Count == 0)
            {
                return allResult;
            }

            var anyResult = EvaluateRuleGroup(anyRules, features, fieldValues, requireAll: false);
            if (anyResult == false)
            {
                return false;
            }

            if (allResult == null || anyResult == null)
            {
                return null;
            }

            return true;
        }

        private static bool? EvaluateRuleGroup(
            IReadOnlyList<ApplicationVisibilityRuleDto> rules,
            IReadOnlyDictionary<string, bool> features,
            IReadOnlyDictionary<string, object?> fieldValues,
            bool requireAll)
        {
            if (rules.Count == 0)
            {
                return true;
            }

            var unresolved = false;

            foreach (var rule in rules)
            {
                var result = EvaluateRule(rule, features, fieldValues);
                if (result == null)
                {
                    unresolved = true;
                    continue;
                }

                if (requireAll && result == false)
                {
                    return false;
                }

                if (!requireAll && result == true)
                {
                    return true;
                }
            }

            if (unresolved)
            {
                return null;
            }

            return requireAll;
        }

        private static bool? EvaluateRule(
            ApplicationVisibilityRuleDto rule,
            IReadOnlyDictionary<string, bool> features,
            IReadOnlyDictionary<string, object?> fieldValues)
        {
            switch (rule.Type.ToLowerInvariant())
            {
                case "featureflag":
                    return !string.IsNullOrWhiteSpace(rule.Flag)
                        && features.TryGetValue(rule.Flag, out var enabled)
                        && enabled;

                case "fieldhasanyvalue":
                    if (string.IsNullOrWhiteSpace(rule.FieldId) || !fieldValues.TryGetValue(rule.FieldId, out var bareValue))
                    {
                        return null;
                    }

                    return ToStringList(bareValue).Any(x => !string.IsNullOrWhiteSpace(x));

                case "fieldvalue":
                    if (string.IsNullOrWhiteSpace(rule.FieldId) || !fieldValues.TryGetValue(rule.FieldId, out var value))
                    {
                        return null;
                    }

                    var values = ToStringList(value);
                    var compareValues = rule.Values.Count > 0 ? rule.Values : (rule.Value != null ? [rule.Value] : []);
                    // Canonical vocabulary per Ph.EasyApply.Abstractions/form-render.md is "equals" / "notEquals" /
                    // "in" / "notIn". "eq" / "ne" are accepted as legacy aliases. Default is "equals" when the
                    // operator is missing (matches the form-render docs example).
                    var op = string.IsNullOrWhiteSpace(rule.Operator) ? "equals" : rule.Operator;

                    return op.ToLowerInvariant() switch
                    {
                        "equals" or "eq" => compareValues.Count == 0
                            ? values.Count > 0
                            : values.Any(x => string.Equals(x, compareValues[0], StringComparison.OrdinalIgnoreCase)),
                        "notequals" or "ne" => compareValues.Count == 0
                            ? values.Count == 0
                            : !values.Any(x => string.Equals(x, compareValues[0], StringComparison.OrdinalIgnoreCase)),
                        "in" => compareValues.Any(values.Contains),
                        "notin" => !compareValues.Any(values.Contains),
                        _ => null
                    };
            }

            return null;
        }

        private static List<string> ToStringList(object? value)
        {
            if (value == null)
            {
                return [];
            }

            if (value is string text)
            {
                return [text];
            }

            if (value is IEnumerable<string> items)
            {
                return items.Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
            }

            if (value is IEnumerable<object> objectItems)
            {
                return objectItems
                    .Select(ToSingleString)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Cast<string>()
                    .ToList();
            }

            if (value is JsonElement json)
            {
                return json.ValueKind switch
                {
                    JsonValueKind.Array => json.EnumerateArray().Select(x => x.ToString()).ToList(),
                    JsonValueKind.Null => [],
                    _ => [json.ToString()]
                };
            }

            return [ToSingleString(value) ?? string.Empty];
        }

        private static string? ToSingleString(object? value)
        {
            if (value == null)
            {
                return null;
            }

            if (value is string text)
            {
                return text;
            }

            if (value is bool boolean)
            {
                return boolean ? bool.TrueString : bool.FalseString;
            }

            if (value is JsonElement json)
            {
                return json.ValueKind switch
                {
                    JsonValueKind.String => json.GetString(),
                    JsonValueKind.True => bool.TrueString,
                    JsonValueKind.False => bool.FalseString,
                    JsonValueKind.Null => null,
                    _ => json.ToString()
                };
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static GeneratedField GenerateLocationField(ApplicationFieldDto field, MockApplicationValueConfig effectiveConfig)
        {
            var questionKey = field.QuestionMetadata?.QuestionKey;
            var baseName = !string.IsNullOrWhiteSpace(questionKey)
                ? questionKey
                : !string.IsNullOrWhiteSpace(field.Name)
                    ? field.Name
                    : field.Id;

            var values = new[]
            {
                CreateLocationValue(field, baseName, "country", effectiveConfig.CountryCode ?? string.Empty),
                CreateLocationValue(field, baseName, "city", effectiveConfig.City ?? string.Empty),
                CreateLocationValue(field, baseName, "region", effectiveConfig.RegionCode ?? string.Empty)
            };

            return new GeneratedField
            {
                GeneratedValue = new Dictionary<string, string?>
                {
                    ["country"] = effectiveConfig.CountryCode,
                    ["city"] = effectiveConfig.City,
                    ["region"] = effectiveConfig.RegionCode
                },
                Values = values
            };
        }

        private static ApplicationSubmissionValueDto CreateLocationValue(ApplicationFieldDto field, string baseName, string component, string value)
        {
            return new ApplicationSubmissionValueDto
            {
                FieldId = $"{field.Id}.{component}",
                Name = $"{baseName}.{component}",
                Value = value,
                QuestionMetadata = field.QuestionMetadata
            };
        }

        private static bool IsLocationField(ApplicationFieldDto field)
        {
            return field.ControlType.Equals("locationGroup", StringComparison.OrdinalIgnoreCase)
                || field.QuestionMetadata?.QuestionType?.Equals("Location", StringComparison.OrdinalIgnoreCase) == true;
        }

        private static bool IsEducationHistoryField(ApplicationFieldDto field)
        {
            return field.QuestionMetadata?.QuestionType?.Equals("EducationHistory", StringComparison.OrdinalIgnoreCase) == true;
        }

        private static GeneratedField GenerateEducationHistoryField(ApplicationFieldDto field, MockApplicationValueConfig effectiveConfig)
        {
            var value = new[]
            {
                new Dictionary<string, object?>
                {
                    ["schoolName"] = effectiveConfig.SchoolName ?? string.Empty,
                    ["degree"] = effectiveConfig.DegreeName ?? string.Empty,
                    ["major"] = effectiveConfig.DisciplineName ?? string.Empty,
                    ["startDate"] = NormalizeDateValue(effectiveConfig.StartDate),
                    ["endDate"] = NormalizeDateValue(effectiveConfig.EndDate),
                    ["isCurrent"] = false
                }
            };

            return new GeneratedField
            {
                GeneratedValue = value,
                Value = new ApplicationSubmissionValueDto
                {
                    FieldId = field.Id,
                    Name = field.Name,
                    Value = value,
                    QuestionMetadata = field.QuestionMetadata
                }
            };
        }

        private sealed record GeneratedField
        {
            public ApplicationSubmissionValueDto? Value { get; init; }

            public IReadOnlyList<ApplicationSubmissionValueDto> Values { get; init; } = [];

            public ApplicationSubmissionFileDto? File { get; init; }

            public object? GeneratedValue { get; init; }
        }

        private sealed record RepeatableSectionGeneration
        {
            public required ApplicationSubmissionValueDto Value { get; init; }

            public int RequiredFieldCount { get; init; }

            public int GeneratedRequiredFieldCount { get; init; }
        }
    }
}
