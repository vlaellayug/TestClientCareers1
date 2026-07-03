using System.Text.Json;
using Ph.Ats.MockAts.Models;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.MockAts.EasyApply
{
    /// <summary>
    /// Builds the v2 generic <see cref="ApplicationFormResponse"/> for the Mock ATS by translating the
    /// stored <see cref="MockScreeningQuestionSet"/> JSON directly into generic field DTOs.
    /// </summary>
    public sealed class MockApplicationFormBuilder
    {
        private const string ScreeningSectionId = "screening";

        public Task<ApplicationFormResponse> BuildAsync(
            ApplicationFormSourceData sourceData,
            ApplicationFormContentDto content,
            ApplicationFormRenderOptions options,
            CancellationToken ct)
        {
            var locale = string.IsNullOrWhiteSpace(sourceData.LanguageCode) ? "en-US" : sourceData.LanguageCode!;

            var sections = new List<ApplicationSectionDto>
            {
                BuildCvSection(content),
                BuildCandidateSection(content)
            };

            var questionSet = DeserializeQuestionSet(sourceData.RawQuestionnairePayload);
            if (questionSet?.RequiresCoverLetter == true)
            {
                sections.Add(BuildCoverLetterSection(content));
            }

            var screeningSection = BuildScreeningSection(questionSet, content);
            if (screeningSection != null)
            {
                sections.Add(screeningSection);
            }

            sections.Add(BuildEducationSection(content));

            var response = new ApplicationFormResponse
            {
                SchemaVersion = options.SchemaVersion,
                FormType = options.FormType,
                FormId = "mock-" + sourceData.JobId,
                Provider = sourceData.Provider.ToString(),
                Locale = locale,
                Job = new ApplicationJobDto
                {
                    JobId = sourceData.JobId,
                    JobReference = sourceData.Reference,
                    JobTitle = sourceData.Title,
                    LocationText = sourceData.LocationDisplay,
                    OriginalId = sourceData.OriginalId
                },
                SuccessPageContent = content.SuccessPageContent,
                IntroContent = BuildIntroContent(content),
                AlreadyAppliedContent = BuildAlreadyAppliedContent(content),
                Features = new Dictionary<string, bool>
                {
                    ["cvParsingEnabled"] = true,
                    ["crmCandidateCreationEnabled"] = false,
                    ["saveAndContinueEnabled"] = true,
                    ["useLastApplicationEnabled"] = true,
                    ["checkExistingApplicationEnabled"] = true,
                    ["coverLetterEnabled"] = true
                },
                Security = new ApplicationSecurityDto
                {
                    AntiForgery = new ApplicationAntiForgeryDto { Required = true }
                },
                Operations = new Dictionary<string, ApplicationOperationDto>
                {
                    ["getForm"] = new() { Method = "GET", Url = "/jobsapi/v1/application/forms/{jobId}" },
                    ["submit"] = new() { Method = "POST", Url = "/jobsapi/v1/application/submissions" },
                    ["checkStatus"] = new() { Method = "GET", Url = "/jobsapi/v1/application/status" },
                    ["parseCv"] = new() { Method = "POST", Url = "/jobsapi/v1/parse/cv" },
                    ["parseCvBase64"] = new() { Method = "POST", Url = "/jobsapi/v1/parse/cvbase64" },
                    ["lookupCountries"] = new() { Method = "POST", Url = "/jobsapi/v1/application/lookups/countries" },
                    ["lookupRegions"] = new() { Method = "POST", Url = "/jobsapi/v1/application/lookups/regions" },
                    ["lookupSchools"] = new() { Method = "POST", Url = "/jobsapi/v1/application/lookups/schools" },
                    ["lookupScreeningOptions"] = new() { Method = "POST", Url = "/jobsapi/v1/application/lookups/screeningOptions" },
                    ["validateMockAnswer"] = new() { Method = "POST", Url = "/jobsapi/v1/application/validation/mock-answer" }
                },
                DataSources = new Dictionary<string, ApplicationDataSourceDto>
                {
                    ["countries"] = new()
                    {
                        SourceMode = "list",
                        Cache = true,
                        Transport = new ApplicationDataSourceTransportDto { OperationRef = "lookupCountries" },
                        Mapping = new ApplicationDataSourceMappingDto()
                    },
                    ["regions"] = new()
                    {
                        SourceMode = "list",
                        Cache = false,
                        Transport = new ApplicationDataSourceTransportDto
                        {
                            OperationRef = "lookupRegions",
                            QueryParams =
                            [
                                new ApplicationQueryParameterDto { Name = "countryCode", Source = "field", FieldId = "country" }
                            ]
                        },
                        Mapping = new ApplicationDataSourceMappingDto()
                    },
                    ["schools"] = new()
                    {
                        SourceMode = "search",
                        Cache = false,
                        Search = new ApplicationDataSourceSearchDto { MinChars = 2 },
                        Transport = new ApplicationDataSourceTransportDto
                        {
                            OperationRef = "lookupSchools",
                            QueryParams =
                            [
                                new ApplicationQueryParameterDto { Name = "term", Source = "searchTerm" }
                            ]
                        },
                        Mapping = new ApplicationDataSourceMappingDto()
                    }
                },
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

        private static MockScreeningQuestionSet? DeserializeQuestionSet(string? questionsRaw)
        {
            if (string.IsNullOrWhiteSpace(questionsRaw))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<MockScreeningQuestionSet>(questionsRaw);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static ApplicationAlreadyAppliedContentDto BuildAlreadyAppliedContent(ApplicationFormContentDto content)
        {
            return new ApplicationAlreadyAppliedContentDto
            {
                Heading = content.AlreadyAppliedAlert,
                ContentHtml = content.AlreadyAppliedCopyHtml
            };
        }

        private static ApplicationSectionDto BuildCandidateSection(ApplicationFormContentDto content)
        {
            content.Sections.TryGetValue("candidate", out var sectionContent);

            return new ApplicationSectionDto
            {
                Id = "candidate",
                Heading = sectionContent?.Heading ?? "About you",
                DescriptionHtml = sectionContent?.DescriptionHtml,
                Step = new ApplicationStepDto { Order = 20 },
                Elements =
                [
                    new ApplicationFieldDto
                    {
                        Id = "firstName", Name = "firstName", FieldCategory = "core",
                        ControlType = "text", DataType = "string", Label = "First name", Required = true,
                        MaxLength = 100, Autocomplete = "given-name",
                        Validation = new ApplicationValidationDto { Required = true, MaxLength = 100 }
                    },
                    new ApplicationFieldDto
                    {
                        Id = "lastName", Name = "lastName", FieldCategory = "core",
                        ControlType = "text", DataType = "string", Label = "Last name", Required = true,
                        MaxLength = 100, Autocomplete = "family-name",
                        Validation = new ApplicationValidationDto { Required = true, MaxLength = 100 }
                    },
                    new ApplicationFieldDto
                    {
                        Id = "emailAddress", Name = "emailAddress", FieldCategory = "core",
                        ControlType = "email", DataType = "string", Label = "Email", Required = true,
                        Autocomplete = "email",
                        Validation = new ApplicationValidationDto { Required = true, Pattern = "^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$" }
                    },
                    new ApplicationFieldDto
                    {
                        Id = "phoneNumber", Name = "phoneNumber", FieldCategory = "core",
                        ControlType = "tel", DataType = "string", Label = "Phone", Required = false,
                        Autocomplete = "tel"
                    },
                    new ApplicationFieldDto
                    {
                        Id = "country", Name = "country", FieldCategory = "core",
                        ControlType = "dropdown", DataType = "string", Label = "Country", Required = true,
                        DataSourceRef = "countries",
                        Validation = new ApplicationValidationDto { Required = true }
                    },
                    new ApplicationFieldDto
                    {
                        Id = "region", Name = "region", FieldCategory = "core",
                        ControlType = "dropdown", DataType = "string", Label = "Region", Required = false,
                        DataSourceRef = "regions",
                        Visibility = new ApplicationVisibilityDto
                        {
                            All =
                            [
                                new ApplicationVisibilityRuleDto { Type = "fieldHasAnyValue", FieldId = "country" }
                            ],
                            OnHide = "clearAndDisable"
                        }
                    }
                ]
            };
        }

        private static ApplicationSectionDto BuildCvSection(ApplicationFormContentDto content)
        {
            content.Sections.TryGetValue("cv", out var sectionContent);

            return new ApplicationSectionDto
            {
                Id = "cv",
                Heading = sectionContent?.Heading ?? "CV",
                DescriptionHtml = sectionContent?.DescriptionHtml,
                Step = new ApplicationStepDto { Order = 10 },
                Elements =
                [
                    new ApplicationFieldDto
                    {
                        Id = "cvFile", Name = "cvFile", FieldCategory = "core",
                        ControlType = "file", DataType = "file", Label = "Upload your CV", Required = true,
                        Validation = new ApplicationValidationDto { Required = true },
                        FileSettings = new ApplicationFileSettingsDto
                        {
                            AcceptedExtensions = [".pdf", ".docx"],
                            AcceptedMimeTypes = ["application/pdf", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"],
                            MaxFileSizeMb = 10,
                            MaxFiles = 1,
                            InputMode = "file",
                            ParseEnabled = true,
                            SaveInDraft = true,
                            SaveAsLastUsed = true
                        }
                    }
                ]
            };
        }

        private static ApplicationSectionDto BuildCoverLetterSection(ApplicationFormContentDto content)
        {
            content.Sections.TryGetValue("coverLetter", out var sectionContent);

            return new ApplicationSectionDto
            {
                Id = "coverLetter",
                Heading = sectionContent?.Heading ?? "Cover letter",
                DescriptionHtml = sectionContent?.DescriptionHtml,
                Step = new ApplicationStepDto { Order = 15 },
                Elements =
                [
                    new ApplicationFieldDto
                    {
                        Id = "coverLetter", Name = "coverLetter", FieldCategory = "core",
                        ControlType = "file", DataType = "file", Label = "Cover letter", Required = true,
                        HelpText = "Upload a short cover letter for this mock vacancy.",
                        Validation = new ApplicationValidationDto { Required = true },
                        Visibility = new ApplicationVisibilityDto
                        {
                            All =
                            [
                                new ApplicationVisibilityRuleDto { Type = "featureFlag", Flag = "coverLetterEnabled" }
                            ],
                            OnHide = "clearAndDisable"
                        },
                        FileSettings = new ApplicationFileSettingsDto
                        {
                            AcceptedExtensions = [".pdf", ".docx"],
                            AcceptedMimeTypes = ["application/pdf", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"],
                            MaxFileSizeMb = 10,
                            MaxFiles = 1,
                            InputMode = "fileOrText",
                            ParseEnabled = false,
                            SaveInDraft = true,
                            SaveAsLastUsed = true
                        }
                    }
                ]
            };
        }

        private static ApplicationSectionDto? BuildScreeningSection(MockScreeningQuestionSet? set, ApplicationFormContentDto content)
        {
            if (set == null || set.Questions.Count == 0)
            {
                return null;
            }

            content.Sections.TryGetValue(ScreeningSectionId, out var sectionContent);

            var fields = set.Questions
                .OrderBy(q => q.Order)
                .Select((q, idx) => MapQuestion(q, set.SetKey, idx))
                .ToList();

            return new ApplicationSectionDto
            {
                Id = ScreeningSectionId,
                Heading = sectionContent?.Heading ?? "Screening questions",
                DescriptionHtml = sectionContent?.DescriptionHtml,
                Step = new ApplicationStepDto { Order = 40 },
                Elements = fields
            };
        }

        private static ApplicationFieldDto MapQuestion(MockScreeningQuestion q, string setKey, int displayOrder)
        {
            var (controlType, dataType) = q.Type switch
            {
                "textarea" => ("textarea", "string"),
                "singleSelect" => ("dropdown", "string"),
                "multiSelect" => ("checkboxGroup", "stringArray"),
                "checkbox" => ("checkbox", "boolean"),
                _ => ("text", "string")
            };

            var metadata = new ApplicationQuestionMetadataDto
            {
                QuestionKey = q.Key,
                QuestionSetKey = setKey,
                QuestionType = q.Type,
                DisplayOrder = displayOrder
            };

            var options = q.Options
                .Select(o => new ApplicationOptionDto
                {
                    Value = o.Value,
                    Label = o.Label,
                    QuestionMetadata = new ApplicationQuestionMetadataDto
                    {
                        QuestionKey = q.Key,
                        OptionKey = o.Key
                    }
                })
                .ToList();

            return new ApplicationFieldDto
            {
                Id = q.Key,
                Name = q.Key,
                FieldCategory = "screening",
                ControlType = controlType,
                DataType = dataType,
                Label = q.Label,
                Required = q.Required,
                DefaultValue = q.DefaultValue,
                Placeholder = q.Placeholder,
                MaxLength = q.MaxLength,
                HelpText = q.HelpText,
                DescriptionHtml = q.DescriptionHtml,
                Options = options,
                Validation = new ApplicationValidationDto
                {
                    Required = q.Required,
                    MaxLength = q.MaxLength,
                    Message = q.ValidationMessage
                },
                ApiValidation = q.ApiValidation
                    ? new ApplicationApiValidationDto
                    {
                        Enabled = true,
                        OperationRef = "validateMockAnswer",
                        Mode = "blurAndSubmit",
                        Request = new ApplicationApiValidationRequestDto
                        {
                            QueryParams =
                            [
                                new ApplicationQueryParameterDto { Name = "fieldId", Source = "field", FieldId = q.Key }
                            ]
                        },
                        Response = new ApplicationApiValidationResponseDto()
                    }
                    : null,
                Visibility = string.IsNullOrWhiteSpace(q.VisibleWhenFieldId)
                    ? null
                    : new ApplicationVisibilityDto
                    {
                        All =
                        [
                            string.IsNullOrWhiteSpace(q.VisibleWhenValue)
                                ? new ApplicationVisibilityRuleDto
                                {
                                    Type = "fieldHasAnyValue",
                                    FieldId = q.VisibleWhenFieldId
                                }
                                : new ApplicationVisibilityRuleDto
                                {
                                    Type = "fieldValue",
                                    FieldId = q.VisibleWhenFieldId,
                                    Operator = "equals",
                                    Value = q.VisibleWhenValue
                                }
                        ],
                        OnHide = "clearAndDisable"
                    },
                QuestionMetadata = metadata
            };
        }

        private static ApplicationSectionDto BuildEducationSection(ApplicationFormContentDto content)
        {
            content.Sections.TryGetValue("education", out var sectionContent);

            return new ApplicationSectionDto
            {
                Id = "education",
                Heading = sectionContent?.Heading ?? "Education",
                DescriptionHtml = sectionContent?.DescriptionHtml,
                Step = new ApplicationStepDto { Order = 30, Optional = true, RemoveIfEmpty = true },
                GroupType = "repeatable",
                RepeatableConfig = new ApplicationRepeatableConfigDto
                {
                    MinEntries = 0,
                    MaxEntries = 5,
                    AtLeastOneRequired = false,
                    AddButtonText = "Add education",
                    RemoveButtonText = "Remove"
                },
                Elements =
                [
                    new ApplicationFieldDto
                    {
                        Id = "school", Name = "school", FieldCategory = "core",
                        ControlType = "dropdown", DataType = "string", Label = "School",
                        DataSourceRef = "schools"
                    },
                    new ApplicationFieldDto
                    {
                        Id = "degree", Name = "degree", FieldCategory = "core",
                        ControlType = "text", DataType = "string", Label = "Degree"
                    },
                    new ApplicationFieldDto
                    {
                        Id = "fieldOfStudy", Name = "fieldOfStudy", FieldCategory = "core",
                        ControlType = "text", DataType = "string", Label = "Field of study"
                    }
                ]
            };
        }
    }
}
