using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Greenhouse.Models;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Constants;
using Ph.EasyApply.Abstractions.Models;
using Umbraco.Cms.Core.Dictionary;

namespace Ph.Ats.Greenhouse.EasyApply
{
    /// <summary>
    /// Builds the generic application form contract for Greenhouse.
    /// </summary>
    public sealed class GreenhouseApplicationFormBuilder : ApplicationFormBuilderBase
    {
        private const string ProviderName = "greenhouse";

        private readonly FeaturesConfig featuresConfig;
        private readonly ICultureDictionaryFactory cultureDictionaryFactory;
        private readonly ILogger<GreenhouseApplicationFormBuilder> logger;

        public GreenhouseApplicationFormBuilder(IOptions<FeaturesConfig> featuresConfig, ICultureDictionaryFactory cultureDictionaryFactory, ILogger<GreenhouseApplicationFormBuilder> logger)
            : base(cultureDictionaryFactory)
        {
            this.featuresConfig = featuresConfig?.Value ?? throw new ArgumentNullException(nameof(featuresConfig));
            this.cultureDictionaryFactory = cultureDictionaryFactory ?? throw new ArgumentNullException(nameof(cultureDictionaryFactory));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Builds the Greenhouse form response for the supplied source data.
        /// </summary>
        public Task<ApplicationFormResponse> BuildAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            ArgumentNullException.ThrowIfNull(sourceData);
            ArgumentNullException.ThrowIfNull(content);

            var job = ParseJob(sourceData.RawQuestionnairePayload);
            var educationRequired = ReadBoolAttribute(sourceData.JobAttributes, "educationRequired");
            var employmentRequired = ReadBoolAttribute(sourceData.JobAttributes, "employmentRequired");
            var questionGroups = ClassifyQuestions(job);
            var sections = BuildSections(content, job, questionGroups, educationRequired, employmentRequired);

            var response = new ApplicationFormResponse
            {
                SchemaVersion = options.SchemaVersion,
                FormType = options.FormType,
                FormId = $"greenhouse-{sourceData.JobId}",
                Provider = ProviderName,
                Locale = sourceData.LanguageCode ?? string.Empty,
                Job = new ApplicationJobDto
                {
                    JobId = sourceData.JobId,
                    JobReference = sourceData.Reference ?? sourceData.JobId,
                    JobTitle = sourceData.Title ?? "[NO TITLE]",
                    LocationText = sourceData.LocationDisplay,
                    OriginalId = sourceData.OriginalId
                },
                SuccessPageContent = content.SuccessPageContent,
                IntroContent = BuildIntroContent(content),
                AlreadyAppliedContent = BuildAlreadyAppliedContent(content),
                Features = BuildFeatures(questionGroups, educationRequired, employmentRequired, content),
                Security = new ApplicationSecurityDto
                {
                    AntiForgery = new ApplicationAntiForgeryDto
                    {
                        Required = true,
                        HeaderName = "RequestVerificationToken",
                        TokenMode = "provided"
                    }
                },
                Operations = BuildOperations(educationRequired),
                DataSources = BuildDataSources(educationRequired),
                Sections = sections
            };

            return Task.FromResult(response);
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

        private Dictionary<string, bool> BuildFeatures(GreenhouseQuestionGroups questionGroups, bool educationRequired, bool employmentRequired, ApplicationFormContentDto content)
        {
            return new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
            {
                ["cvParsingEnabled"] = featuresConfig.CvParsing,
                ["crmCandidateCreationEnabled"] = featuresConfig.CrmCandidateCreation,
                ["questionnaireEnabled"] = questionGroups.ScreeningQuestions?.Count > 0 || questionGroups.LocationQuestions?.Count > 0,
                ["educationRequired"] = educationRequired,
                ["workExperienceRequired"] = employmentRequired,
                ["dynamicSourceEnabled"] = content?.DynamicSourceEnabled ?? false,
                ["demographicQuestionsEnabled"] = questionGroups.DemographicQuestions?.Count > 0,
                ["complianceQuestionsEnabled"] = questionGroups.ComplianceSections?.Count > 0
            };
        }

        private static Dictionary<string, ApplicationOperationDto> BuildOperations(bool educationRequired)
        {
            var operations = new Dictionary<string, ApplicationOperationDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["submit"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Submissions}")
            };

            if (educationRequired)
            {
                operations["lookupEducationSchools"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/educationSchools");
                operations["lookupEducationDegrees"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/educationDegrees");
                operations["lookupEducationDisciplines"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/educationDisciplines");
            }

            return operations;
        }

        private static Dictionary<string, ApplicationDataSourceDto> BuildDataSources(bool educationRequired)
        {
            if (!educationRequired)
            {
                return new Dictionary<string, ApplicationDataSourceDto>(StringComparer.OrdinalIgnoreCase);
            }

            return new Dictionary<string, ApplicationDataSourceDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["educationSchools"] = new ApplicationDataSourceDto
                {
                    SourceMode = "lookup",
                    Cache = false,
                    Search = new ApplicationDataSourceSearchDto { MinChars = 2 },
                    Mapping = new ApplicationDataSourceMappingDto(),
                    Transport = new ApplicationDataSourceTransportDto { OperationRef = "lookupEducationSchools" }
                },
                ["educationDegrees"] = CreateLookupDataSource("lookupEducationDegrees"),
                ["educationDisciplines"] = CreateLookupDataSource("lookupEducationDisciplines")
            };
        }

        private List<ApplicationSectionDto> BuildSections(ApplicationFormContentDto content, GreenhouseJob job, GreenhouseQuestionGroups questionGroups, bool educationRequired, bool employmentRequired)
        {
            var sections = new List<ApplicationSectionDto>();

            var cvSection = BuildCvSection(content, questionGroups.CvQuestions);
            if (cvSection != null) sections.Add(cvSection);

            var candidateSection = BuildCandidateSection(content, questionGroups, content.DynamicSourceEnabled);
            if (candidateSection != null) sections.Add(candidateSection);

            if (employmentRequired && IsSectionEnabled(content, "workExperience"))
            {
                sections.Add(BuildWorkExperienceSection(content));
            }

            if (educationRequired && IsSectionEnabled(content, "educationExperience"))
            {
                sections.Add(BuildEducationSection(content));
            }

            var screeningSection = BuildScreeningSection(content, questionGroups.ScreeningQuestions);
            if (screeningSection != null) sections.Add(screeningSection);

            var demographicSection = BuildDemographicSection(content, job.DemographicQuestions);
            if (demographicSection != null) sections.Add(demographicSection);

            sections.AddRange(BuildComplianceSections(job.Compliance));

            var dataProtectionSection = BuildDataProtectionSection(content, job.DataCompliance);
            if (dataProtectionSection != null) sections.Add(dataProtectionSection);

            return sections;
        }

        private ApplicationSectionDto? BuildCvSection(ApplicationFormContentDto content, IReadOnlyList<Question>? questions)
        {
            if (!IsSectionEnabled(content, "cv") || questions == null)
            {
                return null;
            }

            var fields = questions
                .SelectMany(BuildFileFields)
                .ToList();

            return fields.Count == 0
                ? null
                : new ApplicationSectionDto
                {
                    Id = "cv",
                    Heading = GetSectionHeading(content, "cv", "Your CV or Résumé"),
                    DescriptionHtml = GetSectionDescription(content, "cv"),
                    Step = new ApplicationStepDto { Order = 10, Optional = false, RemoveIfEmpty = false },
                    Elements = fields
                };
        }

        private ApplicationSectionDto? BuildCandidateSection(ApplicationFormContentDto content, GreenhouseQuestionGroups questionGroups, bool dynamicSourceEnabled)
        {
            if (!IsSectionEnabled(content, "candidate"))
            {
                return null;
            }

            var elements = new List<ApplicationFieldDto>();

            if (questionGroups.StandardQuestions != null)
            {
                elements.AddRange(questionGroups.StandardQuestions.SelectMany(BuildStandardFields));
            }

            if (questionGroups.LocationQuestions != null)
            {
                elements.AddRange(questionGroups.LocationQuestions.SelectMany(BuildDynamicFields));
            }

            if (featuresConfig.CrmCandidateCreation)
            {
                elements.Add(new ApplicationFieldDto
                {
                    Id = "crmCandidateConsent",
                    Name = "crmCandidateConsent",
                    FieldCategory = "system",
                    ControlType = "checkbox",
                    DataType = "boolean",
                    Label = "Join Talent Community",
                    DescriptionHtml = content.CrmConsentMessageHtml,
                    Required = false
                });
            }

            elements.Add(new ApplicationFieldDto
            {
                Id = "applicantSource",
                Name = "applicantSource",
                FieldCategory = "system",
                ControlType = "hidden",
                DataType = "string",
                DefaultValue = content.Source,
                Required = false,
                UiHints = BuildApplicantSourceUiHints(content.Source, dynamicSourceEnabled)
            });

            return elements.Count == 0
                ? null
                : new ApplicationSectionDto
                {
                    Id = "candidate",
                    Heading = GetSectionHeading(content, "candidate", "Your Personal Information"),
                    DescriptionHtml = GetSectionDescription(content, "candidate"),
                    Step = new ApplicationStepDto { Order = 20, Optional = false, RemoveIfEmpty = false },
                    Elements = elements
                };
        }

        private static ApplicationUiHintsDto BuildApplicantSourceUiHints(string? fallbackValue, bool dynamicSourceEnabled)
        {
            if (!dynamicSourceEnabled)
            {
                return new ApplicationUiHintsDto { FallbackValue = fallbackValue };
            }

            return new ApplicationUiHintsDto
            {
                ValueResolver = "sessionReferrerToken",
                StorageType = "sessionStorage",
                StorageKey = "ph.hd.referrers",
                PropertyName = "gh_src",
                FallbackValue = fallbackValue
            };
        }

        private static ApplicationSectionDto BuildWorkExperienceSection(ApplicationFormContentDto content)
        {
            return new ApplicationSectionDto
            {
                Id = "workExperience",
                Heading = GetSectionHeading(content, "workExperience", "Work Experience"),
                DescriptionHtml = GetSectionDescription(content, "workExperience"),
                Step = new ApplicationStepDto { Order = 30, Optional = true, RemoveIfEmpty = true },
                GroupType = "repeatable",
                RepeatableConfig = new ApplicationRepeatableConfigDto
                {
                    MinEntries = 0,
                    MaxEntries = 20,
                    AtLeastOneRequired = false,
                    AddButtonText = "Add",
                    RemoveButtonText = "Delete Entry"
                },
                Elements =
                [
                    CreateField("title", "title", "Job Title", true, maxLength: 255),
                    CreateField("company", "company", "Company", true, maxLength: 255),
                    CreateField("startDate", "startDate", "From Date", true, controlType: "date"),
                    CreateField("endDate", "endDate", "To Date", false, controlType: "date"),
                    new ApplicationFieldDto
                    {
                        Id = "current",
                        Name = "current",
                        FieldCategory = "core",
                        ControlType = "checkbox",
                        DataType = "boolean",
                        Label = "Currently Work Here",
                        Required = false
                    }
                ]
            };
        }

        private static ApplicationSectionDto BuildEducationSection(ApplicationFormContentDto content)
        {
            return new ApplicationSectionDto
            {
                Id = "educationExperience",
                Heading = GetSectionHeading(content, "educationExperience", "Education"),
                DescriptionHtml = GetSectionDescription(content, "educationExperience"),
                Step = new ApplicationStepDto { Order = 40, Optional = true, RemoveIfEmpty = true },
                GroupType = "repeatable",
                RepeatableConfig = new ApplicationRepeatableConfigDto
                {
                    MinEntries = 0,
                    MaxEntries = 20,
                    AtLeastOneRequired = false,
                    AddButtonText = "Add",
                    RemoveButtonText = "Delete Entry"
                },
                Elements =
                [
                    CreateSelectField("schoolNameId", "schoolNameId", "School Name", "educationSchools", true),
                    CreateSelectField("degreeId", "degreeId", "Degree", "educationDegrees", true),
                    CreateSelectField("disciplineId", "disciplineId", "Discipline", "educationDisciplines", true),
                    CreateField("startDate", "startDate", "Start Date", true, controlType: "date"),
                    CreateField("endDate", "endDate", "End Date", true, controlType: "date")
                ]
            };
        }

        private static ApplicationSectionDto? BuildScreeningSection(ApplicationFormContentDto content, IReadOnlyList<Question>? questions)
        {
            if (questions is not { Count: > 0 })
            {
                return null;
            }

            return new ApplicationSectionDto
            {
                Id = "screening",
                Heading = GetSectionHeading(content, "screening", "Application Questions"),
                DescriptionHtml = GetSectionDescription(content, "screening"),
                Step = new ApplicationStepDto { Order = 50, Optional = true, RemoveIfEmpty = true },
                Elements = questions
                    .SelectMany(BuildDynamicFields)
                    .ToList()
            };
        }

        private static ApplicationSectionDto? BuildDemographicSection(ApplicationFormContentDto content, DemographicQuestions? demographicQuestions)
        {
            if (demographicQuestions?.Questions is not { Count: > 0 })
            {
                return null;
            }

            return new ApplicationSectionDto
            {
                Id = "demographics",
                Heading = string.IsNullOrWhiteSpace(demographicQuestions.Header)
                    ? GetSectionHeading(content, "voluntaryDisclosures", "Demographic Questions")
                    : demographicQuestions.Header,
                DescriptionHtml = !string.IsNullOrWhiteSpace(demographicQuestions.Description)
                    ? demographicQuestions.Description
                    : GetSectionDescription(content, "voluntaryDisclosures"),
                Step = new ApplicationStepDto { Order = 60, Optional = true, RemoveIfEmpty = true },
                Elements = demographicQuestions.Questions
                    .SelectMany(BuildDynamicFields)
                    .ToList()
            };
        }

        private static List<ApplicationSectionDto> BuildComplianceSections(IReadOnlyList<Compliance>? complianceSections)
        {
            if (complianceSections is not { Count: > 0 })
            {
                return [];
            }

            return complianceSections
                .Where(section => section?.Questions?.Count > 0)
                .Select((section, index) => new ApplicationSectionDto
                {
                    Id = $"compliance-{index + 1}",
                    Heading = string.IsNullOrWhiteSpace(section.Type) ? "Compliance" : ToHeading(section.Type),
                    DescriptionHtml = section.Description,
                    Step = new ApplicationStepDto { Order = 70 + index, Optional = true, RemoveIfEmpty = true },
                    Elements = section.Questions!
                        .SelectMany(BuildDynamicFields)
                        .ToList()
                })
                .Where(section => section.Elements?.Count > 0)
                .ToList();
        }

        private static ApplicationSectionDto? BuildDataProtectionSection(ApplicationFormContentDto content, IReadOnlyList<DataCompliance>? dataCompliance)
        {
            if (!IsSectionEnabled(content, "dataProtection") || !RequiresConsent(dataCompliance))
            {
                return null;
            }

            var consentLabel = content.DataProtectionConsentLabel ?? "I agree to my personal data being stored";

            return new ApplicationSectionDto
            {
                Id = "dataProtection",
                Heading = GetSectionHeading(content, "dataProtection", "Data Protection"),
                DescriptionHtml = GetSectionDescription(content, "dataProtection"),
                Step = new ApplicationStepDto { Order = 90, Optional = false, RemoveIfEmpty = false },
                Elements =
                [
                    new ApplicationFieldDto
                    {
                        Id = "gdprConsent",
                        Name = "gdprConsent",
                        FieldCategory = "core",
                        ControlType = "checkbox",
                        DataType = "boolean",
                        Label = consentLabel,
                        Required = true,
                        Validation = new ApplicationValidationDto
                        {
                            Required = true,
                            Message = consentLabel
                        }
                    }
                ]
            };
        }

        private static bool RequiresConsent(IReadOnlyList<DataCompliance>? items)
        {
            return items?.Any(item =>
                item.RequiresConsent
                || item.RequiresProcessingConsent
                || item.RequiresRetentionConsent) == true;
        }

        private List<ApplicationFieldDto> BuildFileFields(Question question)
        {
            if (question?.Fields is not { Count: > 0 })
            {
                return [];
            }

            return question.Fields
                .Where(field => field != null
                                && field.Type.Equals("input_file", StringComparison.OrdinalIgnoreCase)
                                && !field.Name.Equals("resume_text", StringComparison.OrdinalIgnoreCase)
                                && !field.Name.Equals("cover_letter_text", StringComparison.OrdinalIgnoreCase))
                .Select(field =>
                {
                    var normalized = NormalizeFieldName(field.Name);
                    var id = normalized.Equals("resume", StringComparison.OrdinalIgnoreCase) ? "cvFile"
                        : normalized.Equals("coverLetter", StringComparison.OrdinalIgnoreCase) ? "coverLetterFile"
                        : BuildDynamicFieldId(normalized);

                    return new ApplicationFieldDto
                    {
                        Id = id,
                        Name = id,
                        FieldCategory = normalized is "resume" or "coverLetter" ? "core" : "atsSpecific",
                        ControlType = "file",
                        DataType = "file",
                        Label = question.Label,
                        Required = question.Required,
                        DescriptionHtml = question.Description,
                        QuestionMetadata = CreateQuestionMetadata(field, null),
                        Validation = question.Required
                            ? new ApplicationValidationDto
                            {
                                Required = true,
                                Message = question.Label
                            }
                            : null,
                        FileSettings = new ApplicationFileSettingsDto
                        {
                            AcceptedExtensions = [".pdf", ".doc", ".docx", ".txt", ".rtf"],
                            AcceptedMimeTypes =
                            [
                                "application/pdf",
                                "application/msword",
                                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                                "text/plain",
                                "application/rtf"
                            ],
                            MaxFileSizeMb = 10,
                            MaxFiles = 1,
                            InputMode = "file",
                            ParseEnabled = normalized.Equals("resume", StringComparison.OrdinalIgnoreCase) && featuresConfig.CvParsing,
                            SaveInDraft = true,
                            SaveAsLastUsed = true
                        }
                    };
                })
                .ToList();
        }

        private IEnumerable<ApplicationFieldDto> BuildStandardFields(Question question)
        {
            if (question?.Fields == null)
            {
                yield break;
            }

            foreach (var field in question.Fields)
            {
                if (field == null
                    || field.Type.Equals("input_file", StringComparison.OrdinalIgnoreCase)
                    || field.Name.Equals("resume_text", StringComparison.OrdinalIgnoreCase)
                    || field.Name.Equals("cover_letter_text", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (TryMapStandardField(question, field, out var mapped))
                {
                    yield return mapped;
                }
            }
        }

        private static IEnumerable<ApplicationFieldDto> BuildDynamicFields(Question question)
        {
            if (question == null) yield break;

            foreach (var field in GetRenderableFields(question) ?? [])
            {
                if (field == null) continue;

                yield return new ApplicationFieldDto
                {
                    Id = BuildDynamicFieldId(field.Name),
                    Name = BuildDynamicFieldName(field.Name),
                    FieldCategory = "atsSpecific",
                    ControlType = MapControlType(field),
                    DataType = MapDataType(field),
                    Label = question.Label,
                    Required = question.Required,
                    DescriptionHtml = question.Description,
                    QuestionMetadata = CreateQuestionMetadata(field, null),
                    Options = BuildOptions(question, field),
                    Validation = question.Required
                        ? new ApplicationValidationDto
                        {
                            Required = true,
                            Message = question.Label
                        }
                        : null
                };
            }
        }

        private static List<Field> GetRenderableFields(Question question)
        {
            var fields = question.Fields ?? [];

            if (fields.Count == 0 && !string.IsNullOrWhiteSpace(question.Type))
            {
                return
                [
                    new Field
                    {
                        Name = $"question_{question.Id}",
                        Type = question.Type,
                        Values = question.AnswerOptions?
                            .Select(option => new DataValue
                            {
                                Label = option.Label ?? string.Empty,
                                Value = option.Id
                            })
                            .ToList() ?? []
                    }
                ];
            }

            var fileFields = fields
                .Where(field => field != null && field.Type.Equals("input_file", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (fileFields.Count > 0)
            {
                return fileFields;
            }

            return fields
                .Where(field => field != null
                             && !field.Name.Equals("resume_text", StringComparison.OrdinalIgnoreCase)
                             && !field.Name.Equals("cover_letter_text", StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        private static List<ApplicationOptionDto> BuildOptions(Question question, Field field)
        {
            var sourceOptions = field.Values?.Count > 0
                ? field.Values
                : question.AnswerOptions?.Select(option => new DataValue
                {
                    Label = option.Label ?? string.Empty,
                    Value = option.Id
                }).ToList() ?? [];

            return sourceOptions
                .Select(option => new ApplicationOptionDto
                {
                    Value = ConvertOptionValue(option.Value),
                    Label = option.Label,
                    QuestionMetadata = new ApplicationQuestionMetadataDto
                    {
                        QuestionKey = field.Name,
                        OptionKey = ConvertOptionValue(option.Value),
                        QuestionType = field.Type
                    }
                })
                .ToList();
        }

        private static string ConvertOptionValue(object? value)
        {
            return value switch
            {
                null => string.Empty,
                JsonElement json => json.ToString(),
                _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
            };
        }

        private static ApplicationOperationDto CreateOperation(string method, string url)
        {
            return new ApplicationOperationDto
            {
                Method = method,
                Url = url,
                Enabled = true
            };
        }

        private static ApplicationDataSourceDto CreateLookupDataSource(string operationRef)
        {
            return new ApplicationDataSourceDto
            {
                SourceMode = "lookup",
                Cache = true,
                Mapping = new ApplicationDataSourceMappingDto(),
                Transport = new ApplicationDataSourceTransportDto
                {
                    OperationRef = operationRef
                }
            };
        }

        private static ApplicationQuestionMetadataDto CreateQuestionMetadata(Field field, string? questionSetKey)
        {
            return new ApplicationQuestionMetadataDto
            {
                QuestionKey = field.Name,
                QuestionSetKey = questionSetKey,
                QuestionType = field.Type
            };
        }

        private bool TryMapStandardField(Question question, Field field, out ApplicationFieldDto mappedField)
        {
            if (field == null)
            {
                mappedField = null!;
                return false;
            }

            var normalizedName = NormalizeFieldName(field.Name);

            switch (normalizedName)
            {
                case "firstName":
                    mappedField = CreateStandardField("firstName", "firstName", question, field, "text", "string", "given-name");
                    return true;
                case "lastName":
                    mappedField = CreateStandardField("lastName", "lastName", question, field, "text", "string", "family-name");
                    return true;
                case "emailAddress":
                    mappedField = CreateStandardField("emailAddress", "emailAddress", question, field, "email", "string", "email");
                    return true;
                case "phoneNumber":
                    mappedField = CreatePhoneField(question, field);
                    return true;
                default:
                    mappedField = null!;
                    return false;
            }
        }

        private ApplicationFieldDto CreatePhoneField(Question question, Field field)
        {
            return new ApplicationFieldDto
            {
                Id = "phoneNumber",
                Name = "phoneNumber",
                FieldCategory = "core",
                ControlType = "tel",
                DataType = "string",
                Label = question.Label,
                Required = question.Required,
                DescriptionHtml = question.Description,
                Autocomplete = "tel",
                MaxLength = 20,
                QuestionMetadata = CreateQuestionMetadata(field, null),
                Validation = new ApplicationValidationDto
                {
                    Required = question.Required,
                    MinLength = 5,
                    MaxLength = 20,
                    Pattern = DefaultPhonePattern,
                    Message = GetLocalizedText("Enter a valid phone number.", "Enter a valid phone number.")
                }
            };
        }

        private static ApplicationFieldDto CreateStandardField(string id, string name, Question question, Field field, string controlType, string dataType, string? autocomplete)
        {
            return new ApplicationFieldDto
            {
                Id = id,
                Name = name,
                FieldCategory = "core",
                ControlType = controlType,
                DataType = dataType,
                Label = question.Label,
                Required = question.Required,
                DescriptionHtml = question.Description,
                Autocomplete = autocomplete,
                MaxLength = 255,
                QuestionMetadata = CreateQuestionMetadata(field, null),
                Validation = question.Required
                    ? new ApplicationValidationDto
                    {
                        Required = true,
                        Message = question.Label,
                        MaxLength = 255
                    }
                    : null
            };
        }

        private static ApplicationFieldDto CreateField(string id, string name, string label, bool required, string controlType = "text", int? maxLength = null)
        {
            return new ApplicationFieldDto
            {
                Id = id,
                Name = name,
                FieldCategory = "core",
                ControlType = controlType,
                DataType = controlType == "date" ? "date" : "string",
                Label = label,
                Required = required,
                MaxLength = maxLength,
                Validation = required
                    ? new ApplicationValidationDto
                    {
                        Required = true,
                        Message = label,
                        MaxLength = maxLength
                    }
                    : null
            };
        }

        private static ApplicationFieldDto CreateSelectField(string id, string name, string label, string dataSourceRef, bool required)
        {
            return new ApplicationFieldDto
            {
                Id = id,
                Name = name,
                FieldCategory = "core",
                ControlType = "dropdown",
                DataType = "string",
                Label = label,
                Required = required,
                DataSourceRef = dataSourceRef,
                Validation = required
                    ? new ApplicationValidationDto
                    {
                        Required = true,
                        Message = label
                    }
                    : null
            };
        }

        private static string MapControlType(Field field)
        {
            if (field == null || string.IsNullOrWhiteSpace(field.Type)) return "text";

            return field.Type.ToLowerInvariant() switch
            {
                "multi_value_single_select" => "dropdown",
                "multi_value_multi_select" => "checkboxGroup",
                "textarea" => "textarea",
                "input_file" => "file",
                "input_hidden" => "hidden",
                _ when field.Name?.Contains("email", StringComparison.OrdinalIgnoreCase) == true => "email",
                _ when field.Name?.Contains("phone", StringComparison.OrdinalIgnoreCase) == true => "tel",
                _ when field.Name?.Contains("linkedin", StringComparison.OrdinalIgnoreCase) == true || field.Name?.Contains("website", StringComparison.OrdinalIgnoreCase) == true => "url",
                _ => "text"
            };
        }

        private static string MapDataType(Field field)
        {
            if (field == null || string.IsNullOrWhiteSpace(field.Type)) return "string";

            return field.Type.ToLowerInvariant() switch
            {
                "multi_value_multi_select" => "string[]",
                "input_file" => "file",
                _ => "string"
            };
        }

        private static string BuildDynamicFieldId(string rawName)
        {
            return $"question-{BuildDynamicFieldName(rawName)}";
        }

        private static string BuildDynamicFieldName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName)) return string.Empty;

            var normalized = rawName.Replace("[]", string.Empty, StringComparison.Ordinal);
            var buffer = new char[normalized.Length];
            var index = 0;

            foreach (var character in normalized)
            {
                if (char.IsLetterOrDigit(character))
                {
                    buffer[index++] = char.ToLowerInvariant(character);
                    continue;
                }

                if (index > 0 && buffer[index - 1] != '-')
                {
                    buffer[index++] = '-';
                }
            }

            return new string(buffer, 0, index).Trim('-');
        }

        private static string NormalizeFieldName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName)) return string.Empty;

            var normalized = rawName.Replace("[]", string.Empty, StringComparison.Ordinal);

            return normalized.ToLowerInvariant() switch
            {
                "first_name" => "firstName",
                "last_name" => "lastName",
                "email" => "emailAddress",
                "phone" => "phoneNumber",
                "resume" => "resume",
                "cover_letter" => "coverLetter",
                _ => normalized
            };
        }

        private static GreenhouseQuestionGroups ClassifyQuestions(GreenhouseJob job)
        {
            var standardQuestions = new List<Question>();
            var cvQuestions = new List<Question>();
            var screeningQuestions = new List<Question>();

            foreach (var question in job.Questions ?? [])
            {
                if (question == null) continue;

                var fields = question.Fields ?? [];
                var fieldName = fields.FirstOrDefault()?.Name;

                if (string.Equals(fieldName, "first_name", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(fieldName, "last_name", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(fieldName, "email", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(fieldName, "phone", StringComparison.OrdinalIgnoreCase))
                {
                    standardQuestions.Add(question);
                    continue;
                }

                if (fields.Any(field =>
                    field != null &&
                    (field.Name.Equals("resume", StringComparison.OrdinalIgnoreCase)
                    || field.Name.Equals("cover_letter", StringComparison.OrdinalIgnoreCase)
                    || field.Name.Equals("resume_text", StringComparison.OrdinalIgnoreCase)
                    || field.Name.Equals("cover_letter_text", StringComparison.OrdinalIgnoreCase))))
                {
                    cvQuestions.Add(question);
                    continue;
                }

                screeningQuestions.Add(question);
            }

            return new GreenhouseQuestionGroups(
                standardQuestions,
                cvQuestions,
                screeningQuestions,
                job.LocationQuestions ?? [],
                job.DemographicQuestions?.Questions ?? [],
                job.Compliance ?? []);
        }

        private GreenhouseJob ParseJob(string? rawPayload)
        {
            if (string.IsNullOrWhiteSpace(rawPayload))
            {
                // Throwing here explicitly because if the raw JSON is entirely missing,
                // you cannot build an application form at all. Better to fast-fail safely.
                throw new InvalidOperationException("Greenhouse application source payload was empty.");
            }

            try
            {
                return JsonSerializer.Deserialize<GreenhouseJob>(rawPayload)
                       ?? throw new InvalidOperationException("Greenhouse application source payload deserialized to null.");
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "Unable to parse Greenhouse application source payload.");
                throw new InvalidOperationException("Greenhouse application source payload could not be parsed.");
            }
        }

        private static bool ReadBoolAttribute(IReadOnlyDictionary<string, string?>? attributes, string key)
        {
            return attributes != null
                   && attributes.TryGetValue(key, out var value)
                   && bool.TryParse(value, out var parsed)
                   && parsed;
        }

        private static bool IsSectionEnabled(ApplicationFormContentDto content, string sectionId)
        {
            return !TryGetSectionContent(content, sectionId, out var sectionContent) || sectionContent.Enabled != false;
        }

        private static string GetSectionHeading(ApplicationFormContentDto content, string sectionId, string fallback)
        {
            return TryGetSectionContent(content, sectionId, out var sectionContent) && !string.IsNullOrWhiteSpace(sectionContent.Heading)
                ? sectionContent.Heading
                : fallback;
        }

        private static string? GetSectionDescription(ApplicationFormContentDto content, string sectionId)
        {
            return TryGetSectionContent(content, sectionId, out var sectionContent) && !string.IsNullOrWhiteSpace(sectionContent.DescriptionHtml)
                ? sectionContent.DescriptionHtml
                : null;
        }

        private static bool TryGetSectionContent(ApplicationFormContentDto content, string sectionId, out ApplicationSectionContentDto sectionContent)
        {
            if (content?.Sections != null && content.Sections.TryGetValue(sectionId, out var resolvedContent))
            {
                sectionContent = resolvedContent;
                return true;
            }

            sectionContent = new ApplicationSectionContentDto();
            return false;
        }

        private static string ToHeading(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "Compliance";
            }

            return string.Join(' ',
                value.Split(new[] { '-', '_', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(part => char.ToUpperInvariant(part[0]) + part[1..].ToLowerInvariant()));
        }

        private sealed record GreenhouseQuestionGroups(
            IReadOnlyList<Question> StandardQuestions,
            IReadOnlyList<Question> CvQuestions,
            IReadOnlyList<Question> ScreeningQuestions,
            IReadOnlyList<Question> LocationQuestions,
            IReadOnlyList<Question> DemographicQuestions,
            IReadOnlyList<Compliance> ComplianceSections);

        private string T(string key, string fallback)
        {
            var dictionary = cultureDictionaryFactory.CreateDictionary();
            var value = dictionary[key];

            return string.IsNullOrWhiteSpace(value) || value.Equals(key, StringComparison.Ordinal)
                ? fallback
                : value;
        }
    }
}
