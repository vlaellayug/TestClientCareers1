using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Ashby.Models;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Constants;
using Ph.EasyApply.Abstractions.Models;
using Umbraco.Cms.Core.Dictionary;

namespace Ph.Ats.Ashby.EasyApply
{
    /// <summary>
    /// Builds the generic application form contract for Ashby.
    /// </summary>
    public sealed class AshbyApplicationFormBuilder : ApplicationFormBuilderBase
    {
        private const string ProviderName = "ashby";

        private static readonly HashSet<string> SystemFieldPaths = new(StringComparer.Ordinal)
        {
            "_systemfield_name",
            "_systemfield_email",
            "_systemfield_phone",
            "_systemfield_resume",
            "_systemfield_cover_letter",
            "_systemfield_linkedin_url",
            "_systemfield_website",
            "_systemfield_location_summary",
        };

        private static readonly HashSet<string> FilePaths = new(StringComparer.Ordinal)
        {
            "_systemfield_resume",
            "_systemfield_cover_letter",
        };

        private readonly FeaturesConfig featuresConfig;
        private readonly ILogger<AshbyApplicationFormBuilder> logger;

        public AshbyApplicationFormBuilder(IOptions<FeaturesConfig> featuresConfig, ICultureDictionaryFactory cultureDictionaryFactory, ILogger<AshbyApplicationFormBuilder> logger)
            : base(cultureDictionaryFactory)
        {
            this.featuresConfig = featuresConfig?.Value ?? throw new ArgumentNullException(nameof(featuresConfig));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public Task<ApplicationFormResponse> BuildAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            ArgumentNullException.ThrowIfNull(sourceData);
            ArgumentNullException.ThrowIfNull(content);

            var form = ParseForm(sourceData.RawQuestionnairePayload);
            var sections = BuildSections(form, content);
            var hasSurveys = form.SurveyFormDefinitions?.Any(s => !s.IsArchived) == true;

            return Task.FromResult(new ApplicationFormResponse
            {
                SchemaVersion = options.SchemaVersion,
                FormType = options.FormType,
                FormId = $"ashby-{sourceData.JobId}",
                Provider = ProviderName,
                Locale = sourceData.LanguageCode ?? string.Empty,
                Job = new ApplicationJobDto
                {
                    JobId = sourceData.JobId,
                    JobReference = sourceData.Reference ?? sourceData.JobId,
                    JobTitle = string.IsNullOrWhiteSpace(sourceData.Title) ? "[NO TITLE]" : sourceData.Title,
                    LocationText = sourceData.LocationDisplay,
                    OriginalId = sourceData.OriginalId
                },
                SuccessPageContent = content.SuccessPageContent,
                IntroContent = BuildIntroContent(content),
                AlreadyAppliedContent = BuildAlreadyAppliedContent(content),
                Features = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
                {
                    ["cvParsingEnabled"] = featuresConfig.CvParsing,
                    ["hasSurveyForms"] = hasSurveys,
                    ["dynamicSourceEnabled"] = content?.DynamicSourceEnabled ?? false
                },
                Security = new ApplicationSecurityDto
                {
                    AntiForgery = new ApplicationAntiForgeryDto
                    {
                        Required = true,
                        HeaderName = "RequestVerificationToken",
                        TokenMode = "provided"
                    }
                },
                Operations = new Dictionary<string, ApplicationOperationDto>(StringComparer.OrdinalIgnoreCase)
                {
                    ["submit"] = new ApplicationOperationDto
                    {
                        Method = "POST",
                        Url = $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Submissions}",
                        Enabled = true
                    }
                },
                DataSources = new Dictionary<string, ApplicationDataSourceDto>(StringComparer.OrdinalIgnoreCase),
                Sections = sections
            });
        }

        private static AshbyJobForm ParseForm(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                throw new InvalidOperationException("Ashby form source payload is empty.");
            }

            var form = JsonSerializer.Deserialize<AshbyJobForm>(raw)
                ?? throw new InvalidOperationException("Failed to deserialize Ashby form source payload.");

            return form;
        }

        private static ApplicationIntroContentDto BuildIntroContent(ApplicationFormContentDto content)
        {
            return new ApplicationIntroContentDto
            {
                Heading = content.IntroHeading,
                ContentHtml = content.IntroContentHtml
            };
        }

        private static ApplicationAlreadyAppliedContentDto BuildAlreadyAppliedContent(ApplicationFormContentDto content)
        {
            return new ApplicationAlreadyAppliedContentDto
            {
                Heading = content.AlreadyAppliedAlert,
                ContentHtml = content.AlreadyAppliedCopyHtml
            };
        }

        private List<ApplicationSectionDto> BuildSections(AshbyJobForm form, ApplicationFormContentDto content)
        {
            var sections = new List<ApplicationSectionDto>();
            var order = 10;

            // Application form sections (CV is split out from the main candidate section).
            var allFields = (form.ApplicationFormDefinition?.Sections ?? [])
                .SelectMany(section => (section.Fields ?? []).Select(field => (Section: section, Field: field)))
                .Where(x => x.Field.Field is not null)
                .ToList();

            var cvFields = new List<ApplicationFieldDto>();
            var candidateFields = new List<ApplicationFieldDto>();
            var customSectionGroups = new Dictionary<string, (string Heading, List<ApplicationFieldDto> Fields)>(StringComparer.Ordinal);

            foreach (var (section, formField) in allFields)
            {
                var dto = MapField(formField, surveyDefinitionId: null);
                if (dto is null) continue;

                var path = formField.Field!.Path ?? string.Empty;

                if (FilePaths.Contains(path))
                {
                    cvFields.Add(dto);
                }
                else if (SystemFieldPaths.Contains(path) || string.IsNullOrWhiteSpace(section.Title))
                {
                    candidateFields.Add(dto);
                }
                else
                {
                    var heading = section.Title!;
                    if (!customSectionGroups.TryGetValue(heading, out var group))
                    {
                        group = (heading, []);
                        customSectionGroups[heading] = group;
                    }
                    group.Fields.Add(dto);
                }
            }

            if (cvFields.Count > 0)
            {
                var cvContent = GetSectionContent(content, "cv");
                sections.Add(new ApplicationSectionDto
                {
                    Id = "cv",
                    Heading = GetHeading(cvContent, "Your CV or Résumé"),
                    DescriptionHtml = cvContent?.DescriptionHtml,
                    Enabled = cvContent?.Enabled ?? true,
                    Step = new ApplicationStepDto { Order = order, Optional = false, RemoveIfEmpty = false },
                    Elements = cvFields
                });
                order += 10;
            }

            if (candidateFields.Count > 0)
            {
                var candidateContent = GetSectionContent(content, "candidate");
                sections.Add(new ApplicationSectionDto
                {
                    Id = "candidate",
                    Heading = GetHeading(candidateContent, "About you"),
                    DescriptionHtml = candidateContent?.DescriptionHtml,
                    Enabled = candidateContent?.Enabled ?? true,
                    Step = new ApplicationStepDto { Order = order, Optional = false, RemoveIfEmpty = false },
                    Elements = candidateFields
                });
                order += 10;
            }

            foreach (var (heading, group) in customSectionGroups)
            {
                sections.Add(new ApplicationSectionDto
                {
                    Id = $"custom-{Slugify(heading)}",
                    Heading = group.Heading,
                    Step = new ApplicationStepDto { Order = order, Optional = false, RemoveIfEmpty = true },
                    Elements = group.Fields
                });
                order += 10;
            }

            // Survey sections (EEO/Diversity/Data Consent). Each survey definition becomes its own section.
            foreach (var surveyDef in form.SurveyFormDefinitions ?? [])
            {
                if (surveyDef.IsArchived) continue;

                var surveyFields = (surveyDef.FormDefinition?.Sections ?? [])
                    .SelectMany(s => s.Fields ?? [])
                    .Where(f => f.Field is not null)
                    .Select(f => MapField(f, surveyDefinitionId: surveyDef.Id))
                    .Where(dto => dto is not null)
                    .ToList()!;

                if (surveyFields.Count == 0) continue;

                var optional = string.Equals(surveyDef.SurveyType, "Diversity", StringComparison.OrdinalIgnoreCase);
                var surveyContent = GetSurveySectionContent(content, surveyDef.SurveyType);

                sections.Add(new ApplicationSectionDto
                {
                    Id = $"survey-{surveyDef.Id}",
                    Heading = string.IsNullOrWhiteSpace(surveyDef.Title) ? GetHeading(surveyContent, "Additional questions") : surveyDef.Title!,
                    DescriptionHtml = surveyContent?.DescriptionHtml,
                    Enabled = surveyContent?.Enabled ?? true,
                    Step = new ApplicationStepDto { Order = order, Optional = optional, RemoveIfEmpty = optional },
                    Elements = surveyFields!
                });
                order += 10;
            }

            return sections;
        }

        private static ApplicationSectionContentDto? GetSurveySectionContent(ApplicationFormContentDto content, string? surveyType)
        {
            var key = surveyType switch
            {
                "Diversity" => "voluntaryDisclosures",
                "CandidateDataConsent" => "dataProtection",
                _ => "screening"
            };

            return GetSectionContent(content, key);
        }

        private static ApplicationSectionContentDto? GetSectionContent(ApplicationFormContentDto content, string key)
        {
            return content.Sections.TryGetValue(key, out var section) ? section : null;
        }

        private static string GetHeading(ApplicationSectionContentDto? content, string fallback)
        {
            return string.IsNullOrWhiteSpace(content?.Heading) ? fallback : content.Heading!;
        }

        private ApplicationFieldDto? MapField(AshbyFormField formField, string? surveyDefinitionId)
        {
            var def = formField.Field;
            if (def is null) return null;

            var path = def.Path ?? def.Id;
            var isSurvey = surveyDefinitionId is not null;

            // Survey submissions use the path/name in practice; keep the field id separately on the field DTO.
            var questionKey = isSurvey ? def.Id : path;

            var (controlType, dataType) = MapType(def.Type);
            var label = !string.IsNullOrWhiteSpace(def.Title) ? def.Title : def.HumanReadablePath;
            var category = SystemFieldPaths.Contains(path) ? "system" : isSurvey ? "atsSpecific" : "core";
            var autocomplete = MapAutocomplete(path);
            var validation = BuildValidation(def, formField.IsRequired);
            var options = MapOptions(def);
            var fileSettings = controlType == "file" ? BuildFileSettings(path) : null;
            var uiHints = BuildUiHints(def, isSurvey);

            return new ApplicationFieldDto
            {
                Id = def.Id,
                Name = path ?? def.Id,
                FieldCategory = category,
                ControlType = controlType,
                DataType = dataType,
                Label = label,
                Required = formField.IsRequired,
                Placeholder = null,
                Autocomplete = autocomplete,
                HelpText = formField.DescriptionPlain,
                DescriptionHtml = formField.DescriptionHtml,
                QuestionMetadata = new ApplicationQuestionMetadataDto
                {
                    QuestionKey = questionKey,
                    QuestionSetKey = surveyDefinitionId,
                    QuestionType = def.Type
                },
                Options = options,
                Validation = validation,
                UiHints = uiHints,
                FileSettings = fileSettings
            };
        }

        private static (string ControlType, string DataType) MapType(string ashbyType)
        {
            return ashbyType switch
            {
                "String" => ("text", "string"),
                "LongText" => ("textarea", "string"),
                "Email" => ("email", "string"),
                "Phone" => ("tel", "string"),
                "Number" => ("text", "number"),
                "Boolean" => ("checkbox", "boolean"),
                "Date" => ("date", "date"),
                "File" => ("file", "file"),
                "ValueSelect" => ("dropdown", "string"),
                "MultiValueSelect" => ("checkboxGroup", "string[]"),
                "Location" => ("locationGroup", "object"),
                "RichText" => ("textarea", "string"),
                "Score" => ("dropdown", "number"),
                "EducationHistory" => ("repeatable", "object[]"),
                "SocialLink" => ("url", "string"),
                _ => ("text", "string")
            };
        }

        private static string? MapAutocomplete(string? path)
        {
            return path switch
            {
                "_systemfield_name" => "name",
                "_systemfield_email" => "email",
                "_systemfield_phone" => "tel",
                _ => null
            };
        }

        private ApplicationValidationDto BuildValidation(AshbyFieldDefinition def, bool required)
        {
            return def.Type switch
            {
                "String" => new ApplicationValidationDto { Required = required, MaxLength = 500 },
                "LongText" => new ApplicationValidationDto { Required = required, MaxLength = 5000 },
                "Email" => new ApplicationValidationDto { Required = required, Pattern = @"^[^\s@]+@[^\s@]+\.[^\s@]+$", MaxLength = 320 },
                "Phone" => new ApplicationValidationDto { Required = required, Pattern = DefaultPhonePattern },
                _ => new ApplicationValidationDto { Required = required }
            };
        }

        private static IReadOnlyList<ApplicationOptionDto> MapOptions(AshbyFieldDefinition def)
        {
            if (def.Type == "Score")
            {
                return [
                    new() { Value = "1", Label = "1" },
                    new() { Value = "2", Label = "2" },
                    new() { Value = "3", Label = "3" },
                    new() { Value = "4", Label = "4" }
                ];
            }

            if (def.SelectableValues is null) return [];

            return def.SelectableValues
                .Select(v => new ApplicationOptionDto { Value = v.Value, Label = v.Label })
                .ToList();
        }

        private static ApplicationFileSettingsDto BuildFileSettings(string path)
        {
            return new ApplicationFileSettingsDto
            {
                AcceptedExtensions = [".pdf", ".docx"],
                AcceptedMimeTypes = ["application/pdf", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"],
                MaxFileSizeMb = 10,
                MaxFiles = 1,
                ParseEnabled = path == "_systemfield_resume"
            };
        }

        private static ApplicationUiHintsDto? BuildUiHints(AshbyFieldDefinition def, bool isSurvey)
        {
            string? inputMode = def.Type == "Number" ? "numeric" : null;
            bool? isSurveyField = isSurvey ? true : null;

            if (inputMode is null && isSurveyField is null)
            {
                return null;
            }

            return new ApplicationUiHintsDto
            {
                InputMode = inputMode,
                IsSurveyField = isSurveyField
            };
        }

        private static string Slugify(string input)
        {
            var chars = input.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray();
            return new string(chars).Trim('-');
        }
    }
}
