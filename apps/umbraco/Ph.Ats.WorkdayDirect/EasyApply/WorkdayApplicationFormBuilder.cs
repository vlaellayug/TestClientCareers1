using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Rest;
using Ph.Ats.WorkdayDirect.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Constants;
using Ph.EasyApply.Abstractions.Models;
using Umbraco.Cms.Core.Dictionary;

namespace Ph.Ats.WorkdayDirect.EasyApply
{
    /// <summary>
    /// Builds the generic application form contract for Workday.
    /// </summary>
    public sealed class WorkdayApplicationFormBuilder : ApplicationFormBuilderBase
    {
        private const string ProviderName = "workday";

        private readonly IWorkdayLookupService lookupService;
        private readonly IWorkdayRestClient workdayRestClient;
        private readonly FeaturesConfig featuresConfig;
        private readonly WorkdayApply applyConfig;
        private readonly IPersonalDataSettingsProvider personalDataSettingsProvider;
        private readonly ICultureDictionaryFactory cultureDictionaryFactory;
        private readonly ILogger<WorkdayApplicationFormBuilder> logger;

        public WorkdayApplicationFormBuilder(IWorkdayLookupService lookupService, IWorkdayRestClient workdayRestClient, IOptions<FeaturesConfig> featuresConfig,
            IOptions<WorkdayConfig> workdayConfig, IPersonalDataSettingsProvider personalDataSettingsProvider, ICultureDictionaryFactory cultureDictionaryFactory, ILogger<WorkdayApplicationFormBuilder> logger)
            : base(cultureDictionaryFactory)
        {
            this.lookupService = lookupService;
            this.workdayRestClient = workdayRestClient;
            this.featuresConfig = featuresConfig.Value;
            this.applyConfig = workdayConfig.Value.Apply;
            this.personalDataSettingsProvider = personalDataSettingsProvider;
            this.cultureDictionaryFactory = cultureDictionaryFactory;
            this.logger = logger;
        }

        /// <summary>
        /// Asynchronously constructs a comprehensive application form response by aggregating job data,
        /// compliance settings, and questionnaire structures.
        /// </summary>
        /// <param name="sourceData">The raw data source containing job details, locations, and questionnaire payloads.</param>
        /// <param name="content">The localized content and text elements to be used within the form.</param>
        /// <param name="config">The global apply config</param>
        /// <param name="ct">A cancellation token to observe while waiting for asynchronous operations.</param>
        /// <returns>A fully initialized <see cref="ApplicationFormResponse"/> ready for client-side rendering.</returns>
        public async Task<ApplicationFormResponse> BuildAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct)
        {
            var locale = WorkdayLocaleHelper.ResolveLocale(sourceData.LanguageCode);
            var jobCountryCode = (sourceData.Locations.Count > 0
                ? sourceData.Locations[0].CountryCode
                : null)
                ?? sourceData.JobAttributes.GetValueOrDefault("countryCode");
            var personalDataSettings = personalDataSettingsProvider.GetSettingsForCountry(jobCountryCode ?? string.Empty);
            var questionnaires = ParseQuestionnaires(sourceData.RawQuestionnairePayload);
            var voluntaryDisclosureOptions = await GetVoluntaryDisclosureOptionsAsync(personalDataSettings, jobCountryCode, locale, ct);
            var defaultPhoneTypeId = await ResolveDefaultPhoneTypeIdAsync(locale, ct);

            return WithCulture(locale, () => new ApplicationFormResponse
            {
                SchemaVersion = options.SchemaVersion,
                FormType = options.FormType,
                FormId = $"{ProviderName}-{sourceData.Reference}",
                Provider = ProviderName,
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
                Features = BuildFeatures(questionnaires.Count > 0, personalDataSettings),
                Security = new ApplicationSecurityDto
                {
                    AntiForgery = new ApplicationAntiForgeryDto
                    {
                        Required = true,
                        HeaderName = "RequestVerificationToken",
                        TokenMode = "provided"
                    }
                },
                Operations = BuildOperations(),
                DataSources = BuildDataSources(),
                Sections = BuildSections(content, personalDataSettings, questionnaires, voluntaryDisclosureOptions, defaultPhoneTypeId)
            });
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

        private Dictionary<string, bool> BuildFeatures(bool hasQuestionnaire, PersonalDataCollectionSettings personalDataSettings)
        {
            return new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
            {
                ["cvParsingEnabled"] = featuresConfig.CvParsing,
                ["crmCandidateCreationEnabled"] = featuresConfig.CrmCandidateCreation,
                ["saveAndContinueEnabled"] = true,
                ["useLastApplicationEnabled"] = true,
                ["checkExistingApplicationEnabled"] = true,
                ["coverLetterEnabled"] = false,
                ["voluntaryDisclosuresEnabled"] = personalDataSettings.AnyEnabled,
                ["questionnaireEnabled"] = hasQuestionnaire
            };
        }

        private static Dictionary<string, ApplicationOperationDto> BuildOperations()
        {
            return new Dictionary<string, ApplicationOperationDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["submit"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Submissions}"),
                ["status"] = CreateOperation("GET", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Status}"),
                ["lookupCountries"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/countries"),
                ["lookupRegions"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/regions"),
                ["lookupPhoneTypes"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/phoneTypes"),
                ["lookupPhoneCountryCodes"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/phoneCountryCodes"),
                ["lookupPhoneCodeForCountry"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/phoneCodeForCountry"),
                ["lookupDegreeTypes"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/degreeTypes"),
                ["lookupFieldsOfStudy"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/fieldsOfStudy"),
                ["lookupLanguages"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/languages"),
                ["lookupLanguageAbility"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/languageAbility"),
                ["lookupLanguageProficiency"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/languageProficiency"),
                ["lookupGenderTypes"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/genders"),
                ["lookupEthnicities"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/ethnicities"),
                ["lookupVeteranStatuses"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/veteranStatuses"),
                ["validatePhoneNumber"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Validation}/validatePhoneNumber")
            };
        }

        private static Dictionary<string, ApplicationDataSourceDto> BuildDataSources()
        {
            return new Dictionary<string, ApplicationDataSourceDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["countries"] = CreateLookupDataSource("lookupCountries"),
                ["regions"] = CreateLookupDataSource(
                    "lookupRegions",
                    [new ApplicationQueryParameterDto { Name = "countryCode", Source = "field", FieldId = "country" }]),
                ["phoneTypes"] = CreateLookupDataSource("lookupPhoneTypes"),
                ["phoneCountryCodes"] = CreateLookupDataSource("lookupPhoneCountryCodes"),
                ["phoneCodeForCountry"] = CreateLookupDataSource(
                    "lookupPhoneCodeForCountry",
                    [new ApplicationQueryParameterDto { Name = "countryCode", Source = "field", FieldId = "country" }]),
                ["degreeTypes"] = CreateLookupDataSource("lookupDegreeTypes"),
                ["fieldsOfStudy"] = CreateLookupDataSource("lookupFieldsOfStudy"),
                ["languages"] = CreateLookupDataSource("lookupLanguages"),
                ["languageAbility"] = CreateLookupDataSource("lookupLanguageAbility"),
                ["languageProficiency"] = CreateLookupDataSource("lookupLanguageProficiency")
            };
        }

        private List<ApplicationSectionDto> BuildSections(ApplicationFormContentDto content, PersonalDataCollectionSettings personalDataSettings, IReadOnlyList<Questionnaire> questionnaires, WorkdayVoluntaryDisclosureOptions voluntaryDisclosureOptions, string? defaultPhoneTypeId)
        {
            var sections = new List<ApplicationSectionDto>();

            if (IsSectionEnabled(content, "cv"))
            {
                sections.Add(BuildCvSection(content));
            }

            if (IsSectionEnabled(content, "candidate"))
            {
                sections.Add(BuildCandidateSection(content, defaultPhoneTypeId, voluntaryDisclosureOptions.ApplicantSources));
            }

            if (IsSectionEnabled(content, "workExperience"))
            {
                sections.Add(BuildWorkExperienceSection(content));
            }

            if (IsSectionEnabled(content, "educationExperience"))
            {
                sections.Add(BuildEducationSection(content));
            }

            if (IsSectionEnabled(content, "languageSkills"))
            {
                sections.Add(BuildLanguageSection(content));
            }

            if (IsSectionEnabled(content, "skills"))
            {
                sections.Add(BuildSkillsSection(content));
            }

            if (IsSectionEnabled(content, "socialLinks"))
            {
                sections.Add(BuildSocialLinksSection(content));
            }

            if (questionnaires.Count > 0 && HasSectionContent(content, "screening"))
            {
                sections.Add(BuildScreeningIntroSection(content));
            }

            sections.AddRange(questionnaires.Select(questionnaire => BuildQuestionnaireSection(content, questionnaire)));

            if (personalDataSettings.AnyEnabled && IsSectionEnabled(content, "voluntaryDisclosures"))
            {
                sections.Add(BuildVoluntaryDisclosuresSection(content, personalDataSettings, voluntaryDisclosureOptions));
            }

            if (IsSectionEnabled(content, "dataProtection"))
            {
                sections.Add(BuildDataProtectionSection(content));
            }

            return sections;
        }

        private ApplicationSectionDto BuildCvSection(ApplicationFormContentDto content)
        {
            return new ApplicationSectionDto
            {
                Id = "cv",
                Heading = GetSectionHeading(content, "cv", T("Your CV or Résumé", "Your CV or Résumé")),
                DescriptionHtml = GetSectionDescription(content, "cv"),
                Step = new ApplicationStepDto { Order = 10, Optional = false, RemoveIfEmpty = false },
                Elements =
                [
                    new ApplicationFieldDto
                    {
                        Id = "cvFile",
                        Name = "cvFile",
                        FieldCategory = "core",
                        ControlType = "file",
                        DataType = "file",
                        Label = T("Upload File", "Upload File"),
                        Required = true,
                        Validation = new ApplicationValidationDto
                        {
                            Required = true,
                            Message = T("Upload File", "Upload File")
                        },
                        FileSettings = new ApplicationFileSettingsDto
                        {
                            AcceptedExtensions = [".pdf", ".docx"],
                            AcceptedMimeTypes =
                            [
                                "application/pdf",
                                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                            ],
                            MaxFileSizeMb = 10,
                            MaxFiles = 1,
                            InputMode = "file",
                            ParseEnabled = featuresConfig.CvParsing,
                            SaveInDraft = true,
                            SaveAsLastUsed = true
                        }
                    }
                ]
            };
        }

        private ApplicationSectionDto BuildCandidateSection(ApplicationFormContentDto content, string? defaultPhoneTypeId, IReadOnlyList<ApplicationOptionDto> applicantSources)
        {
            var elements = new List<ApplicationFieldDto>
            {
                CreateField("firstName", "firstName", T("First Name", "First Name"), true, maxLength: 50, autocomplete: "given-name"),
                CreateField("lastName", "lastName", T("Last Name", "Last Name"), true, maxLength: 50, autocomplete: "family-name")
            };

            // Preferred name is only offered when the tenant's "Collect Preferred Names" setting is enabled
            // and mirrored by this flag; sending a preferred name otherwise causes Workday to reject the application.
            if (applyConfig.CollectPreferredName)
            {
                elements.Add(CreateField("preferredFirstName", "preferredFirstName", T("Preferred First Name", "Preferred First Name"), false, maxLength: 50, autocomplete: "given-name"));
                elements.Add(CreateField("preferredLastName", "preferredLastName", T("Preferred Last Name", "Preferred Last Name"), false, maxLength: 50, autocomplete: "family-name"));
            }

            elements.AddRange(
            [
                CreateSelectField("country", "country", T("Country of Residence", "Country of Residence"), "countries", true),
                CreateField("emailAddress", "emailAddress", T("Email Address", "Email Address"), true, "email", maxLength: 200, autocomplete: "email"),
            ]);

            // Street address is only offered when the tenant's address configuration accepts Address Line 1
            // across the countries in use and this flag is enabled; sending it otherwise risks Workday
            // rejecting the application on a per-country address validation.
            if (applyConfig.CollectStreetAddress)
            {
                elements.Add(CreateField("addressLine1", "addressLine1", T("Street Address", "Street Address"), true, maxLength: 100, autocomplete: "address-line1"));
            }

            elements.AddRange(
            [
                CreateField("city", "city", T("City of Residence", "City of Residence"), true, maxLength: 50, autocomplete: "address-level2"),
                CreateSelectField("regionCode", "regionCode", T("State", "State"), "regions"),
                CreateField("postCode", "postCode", T("Postal Zip Code", "Postal Zip Code"), true, maxLength: 12, autocomplete: "postal-code"),
                CreateSelectField("phoneType", "phoneType", T("Phone Type", "Phone Type"), "phoneTypes", true, defaultValue: defaultPhoneTypeId),
                CreateSelectField("phoneCode", "phoneCode", T("Phone Country Code", "Phone Country Code"), "phoneCountryCodes", true),
                new ApplicationFieldDto
                {
                    Id = "phoneNumber",
                    Name = "phoneNumber",
                    FieldCategory = "core",
                    ControlType = "text",
                    DataType = "string",
                    Label = T("Phone Number", "Phone Number"),
                    Required = true,
                    Autocomplete = "tel",
                    Validation = new ApplicationValidationDto
                    {
                        Required = true,
                        MinLength = 5,
                        MaxLength = 20,
                        Pattern = DefaultPhonePattern,
                        Message = GetLocalizedText("Enter a valid phone number.", "Enter a valid phone number.")
                    },
                    ApiValidation = new ApplicationApiValidationDto
                    {
                        Enabled = true,
                        OperationRef = "validatePhoneNumber",
                        Mode = "blurAndSubmit",
                        Request = new ApplicationApiValidationRequestDto
                        {
                            QueryParams =
                            [
                                new ApplicationQueryParameterDto { Name = "phoneType", Source = "field", FieldId = "phoneType" },
                                new ApplicationQueryParameterDto { Name = "phoneCode", Source = "field", FieldId = "phoneCode" }
                            ]
                        },
                        Response = new ApplicationApiValidationResponseDto
                        {
                            ValidField = "isValid",
                            MessageField = "message"
                        }
                    }
                },
                new ApplicationFieldDto
                {
                    Id = "crmCandidateConsent",
                    Name = "crmCandidateConsent",
                    FieldCategory = "system",
                    ControlType = "checkbox",
                    DataType = "boolean",
                    Label = T("Join Talent Community", "Join Talent Community"),
                    DescriptionHtml = content.CrmConsentMessageHtml,
                    Required = false,
                    Visibility = new ApplicationVisibilityDto
                    {
                        All =
                        [
                            new ApplicationVisibilityRuleDto
                            {
                                Type = "featureFlag",
                                Flag = "crmCandidateCreationEnabled"
                            }
                        ]
                    }
                },
                applicantSources.Count > 0
                    ? CreateSelectField("applicantSource", "applicantSource", T("Candidate Source", "How did you hear about us?"), applicantSources, required: true, defaultValue: content.Source)
                    : new ApplicationFieldDto
                    {
                        Id = "applicantSource",
                        Name = "applicantSource",
                        FieldCategory = "system",
                        ControlType = "hidden",
                        DataType = "string",
                        DefaultValue = content.Source,
                        Required = false
                    }
            ]);

            return new ApplicationSectionDto
            {
                Id = "candidate",
                Heading = GetSectionHeading(content, "candidate", T("Your Personal Information", "Your Personal Information")),
                DescriptionHtml = GetSectionDescription(content, "candidate"),
                Step = new ApplicationStepDto { Order = 20, Optional = false, RemoveIfEmpty = false },
                Elements = elements
            };
        }

        private ApplicationSectionDto BuildWorkExperienceSection(ApplicationFormContentDto content)
        {
            return new ApplicationSectionDto
            {
                Id = "workExperience",
                Heading = GetSectionHeading(content, "workExperience", T("Work Experience", "Work Experience")),
                DescriptionHtml = GetSectionDescription(content, "workExperience"),
                Step = new ApplicationStepDto { Order = 30, Optional = true, RemoveIfEmpty = true },
                GroupType = "repeatable",
                RepeatableConfig = new ApplicationRepeatableConfigDto
                {
                    MinEntries = 0,
                    MaxEntries = 20,
                    AtLeastOneRequired = false,
                    AddButtonText = T("Add Button", "Add"),
                    RemoveButtonText = T("Delete Entry", "Delete Entry")
                },
                Elements =
                [
                    CreateField("jobTitle", "jobTitle", T("Job Title", "Job Title"), true, maxLength: 100),
                    CreateField("company", "company", T("Company", "Company"), true, maxLength: 100),
                    CreateField("location", "location", T("Location", "Location"), false, maxLength: 100),
                    new ApplicationFieldDto
                    {
                        Id = "current",
                        Name = "current",
                        FieldCategory = "core",
                        ControlType = "checkbox",
                        DataType = "boolean",
                        Label = T("Currently Work Here", "Currently Work Here"),
                        Required = false
                    },
                    CreateField("from", "from", T("From Date", "From Date"), true, "date"),
                    CreateField("to", "to", T("To Date", "To Date"), true, "date"),
                    new ApplicationFieldDto
                    {
                        Id = "description",
                        Name = "description",
                        FieldCategory = "core",
                        ControlType = "textarea",
                        DataType = "string",
                        Label = T("Role Description", "Role Description"),
                        Required = false,
                        MaxLength = 500
                    }
                ]
            };
        }

        private ApplicationSectionDto BuildEducationSection(ApplicationFormContentDto content)
        {
            return new ApplicationSectionDto
            {
                Id = "educationExperience",
                Heading = GetSectionHeading(content, "educationExperience", T("Education", "Education")),
                DescriptionHtml = GetSectionDescription(content, "educationExperience"),
                Step = new ApplicationStepDto { Order = 40, Optional = true, RemoveIfEmpty = true },
                GroupType = "repeatable",
                RepeatableConfig = new ApplicationRepeatableConfigDto
                {
                    MinEntries = 0,
                    MaxEntries = 20,
                    AtLeastOneRequired = false,
                    AddButtonText = T("Add Button", "Add"),
                    RemoveButtonText = T("Delete Entry", "Delete Entry")
                },
                Elements =
                [
                    CreateField("schoolName", "schoolName", T("School Name", "School Name"), true, maxLength: 200),
                    CreateSelectField("degree", "degree", T("School Qualification", "School Qualification"), "degreeTypes"),
                    CreateSelectField("fieldOfStudy", "fieldOfStudy", T("School Field", "School Field"), "fieldsOfStudy"),
                    CreateField("gradeAverage", "gradeAverage", T("School Grade", "School Grade"), false, maxLength: 20)
                ]
            };
        }

        private ApplicationSectionDto BuildLanguageSection(ApplicationFormContentDto content)
        {
            var elements = new List<ApplicationFieldDto>
            {
                CreateSelectField("spoken", "spoken", T("Language Spoken", "Language Spoken"), "languages", true)
            };

            // Ability and proficiency are only offered when the tenant's enabled Language Ability Types and
            // Language Proficiency Levels have been configured as WorkdayLookupFilters allowlists and this flag
            // is enabled; sending a value outside the tenant's configured lists causes Workday to reject the
            // whole application.
            if (applyConfig.CollectLanguageAbility)
            {
                elements.Add(CreateSelectField("ability", "ability", T("Language Ability", "Language Ability"), "languageAbility", true));
                elements.Add(CreateSelectField("proficiency", "proficiency", T("Language Proficiency", "Language Proficiency"), "languageProficiency", false));
            }

            elements.Add(new ApplicationFieldDto
            {
                Id = "fluent",
                Name = "fluent",
                FieldCategory = "core",
                ControlType = "checkbox",
                DataType = "boolean",
                Label = T("Fluent In Language", "Fluent In Language"),
                Required = false
            });

            return new ApplicationSectionDto
            {
                Id = "languageSkills",
                Heading = GetSectionHeading(content, "languageSkills", T("Languages", "Languages")),
                DescriptionHtml = GetSectionDescription(content, "languageSkills"),
                Step = new ApplicationStepDto { Order = 50, Optional = true, RemoveIfEmpty = true },
                GroupType = "repeatable",
                RepeatableConfig = new ApplicationRepeatableConfigDto
                {
                    MinEntries = 0,
                    MaxEntries = 20,
                    AtLeastOneRequired = false,
                    AddButtonText = T("Add Button", "Add"),
                    RemoveButtonText = T("Delete Entry", "Delete Entry")
                },
                Elements = elements
            };
        }

        private ApplicationSectionDto BuildSkillsSection(ApplicationFormContentDto content)
        {
            return new ApplicationSectionDto
            {
                Id = "skills",
                Heading = GetSectionHeading(content, "skills", T("Skills", "Skills")),
                DescriptionHtml = GetSectionDescription(content, "skills"),
                Step = new ApplicationStepDto { Order = 60, Optional = true, RemoveIfEmpty = true },
                Elements =
                [
                    new ApplicationFieldDto
                    {
                        Id = "skills",
                        Name = "skills",
                        FieldCategory = "core",
                        ControlType = "multiselect",
                        DataType = "string[]",
                        Label = T("Skills", "Skills"),
                        Required = false,
                        MaxLength = 500
                    }
                ]
            };
        }

        private ApplicationSectionDto BuildSocialLinksSection(ApplicationFormContentDto content)
        {
            return new ApplicationSectionDto
            {
                Id = "socialLinks",
                Heading = GetSectionHeading(content, "socialLinks", T("Social Links", "Social Links")),
                DescriptionHtml = GetSectionDescription(content, "socialLinks"),
                Step = new ApplicationStepDto { Order = 70, Optional = true, RemoveIfEmpty = true },
                GroupType = "repeatable",
                RepeatableConfig = new ApplicationRepeatableConfigDto
                {
                    MinEntries = 0,
                    MaxEntries = 3,
                    AtLeastOneRequired = false,
                    AddButtonText = T("Add Button", "Add"),
                    RemoveButtonText = T("Delete Entry", "Delete Entry")
                },
                Elements =
                [
                    new ApplicationFieldDto
                    {
                        Id = "url",
                        Name = "url",
                        FieldCategory = "core",
                        ControlType = "url",
                        DataType = "string",
                        Label = T("Link", "Link"),
                        Required = false
                    }
                ]
            };
        }

        private ApplicationSectionDto BuildScreeningIntroSection(ApplicationFormContentDto content)
        {
            return new ApplicationSectionDto
            {
                Id = "screening",
                Heading = GetSectionHeading(content, "screening", T("Application Questions", "Application Questions")),
                DescriptionHtml = GetSectionDescription(content, "screening"),
                Step = new ApplicationStepDto { Order = 75, Optional = false, RemoveIfEmpty = true },
                Elements = []
            };
        }

        private ApplicationSectionDto BuildQuestionnaireSection(ApplicationFormContentDto content, Questionnaire questionnaire)
        {
            return new ApplicationSectionDto
            {
                Id = $"questionnaire-{questionnaire.QuestionnaireId}",
                Heading = GetSectionHeading(content, "questionnaire", T("Application Questions", "Application Questions")),
                DescriptionHtml = questionnaire.Instructions,
                Step = new ApplicationStepDto { Order = 80, Optional = false, RemoveIfEmpty = true },
                GroupType = "standard",
                Elements = questionnaire.Questions
                    .OrderBy(q => q.Order, WorkdayQuestionOrderComparer.Instance)
                    .Select((q, index) => BuildQuestionField(questionnaire, q, index))
                    .ToList()
            };
        }

        private ApplicationSectionDto BuildVoluntaryDisclosuresSection(ApplicationFormContentDto content, PersonalDataCollectionSettings personalDataSettings, WorkdayVoluntaryDisclosureOptions voluntaryDisclosureOptions)
        {
            var fields = new List<ApplicationFieldDto>();

            if (personalDataSettings.Gender)
            {
                fields.Add(CreateSelectField("gender", "gender", T("Gender", "Gender"), voluntaryDisclosureOptions.Genders, required: true));
            }

            if (personalDataSettings.Ethnicity)
            {
                fields.Add(CreateSelectField("ethnicity", "ethnicity", T("Ethnicity", "Ethnicity"), voluntaryDisclosureOptions.Ethnicities));
            }

            if (personalDataSettings.VeteranStatus)
            {
                fields.Add(CreateSelectField("veteranStatus", "veteranStatus", T("Veteran Status", "Veteran Status"), voluntaryDisclosureOptions.VeteranStatuses));
            }

            return new ApplicationSectionDto
            {
                Id = "voluntaryDisclosures",
                Heading = GetSectionHeading(content, "voluntaryDisclosures", T("Voluntary Disclosures", "Voluntary Disclosures")),
                DescriptionHtml = GetSectionDescription(content, "voluntaryDisclosures"),
                Step = new ApplicationStepDto { Order = 90, Optional = false, RemoveIfEmpty = false },
                Elements = fields
            };
        }

        private ApplicationSectionDto BuildDataProtectionSection(ApplicationFormContentDto content)
        {
            return new ApplicationSectionDto
            {
                Id = "dataProtection",
                Heading = GetSectionHeading(content, "dataProtection", T("Data Protection", "Data Protection")),
                DescriptionHtml = GetSectionDescription(content, "dataProtection"),
                Step = new ApplicationStepDto { Order = 100, Optional = false, RemoveIfEmpty = false },
                Elements =
                [
                    new ApplicationFieldDto
                    {
                        Id = "gdprConsent",
                        Name = "gdprConsent",
                        FieldCategory = "core",
                        ControlType = "checkbox",
                        DataType = "boolean",
                        Label = content.DataProtectionConsentLabel ?? T("I agree to my personal data being stored", "I agree to my personal data being stored"),
                        Required = true,
                        Validation = new ApplicationValidationDto
                        {
                            Required = true,
                            Message = content.DataProtectionConsentLabel ?? T("I agree to my personal data being stored", "I agree to my personal data being stored")
                        }
                    }
                ]
            };
        }

        private static ApplicationFieldDto BuildQuestionField(Questionnaire questionnaire, Question question, int displayOrder)
        {
            return new ApplicationFieldDto
            {
                Id = $"question-{question.Id}",
                Name = $"question-{question.Id}",
                FieldCategory = "atsSpecific",
                ControlType = MapQuestionControlType(question),
                DataType = MapQuestionDataType(question),
                Label = question.Name,
                DescriptionHtml = question.Body,
                Required = question.Required,
                Options = question.Answers
                    .Select(answer => new ApplicationOptionDto
                    {
                        Value = answer.Id,
                        Label = answer.Name,
                        QuestionMetadata = new ApplicationQuestionMetadataDto
                        {
                            QuestionKey = question.Id,
                            QuestionSetKey = questionnaire.QuestionnaireId,
                            QuestionOrder = question.Order,
                            OptionKey = answer.Id,
                            QuestionType = question.Type,
                            DisplayOrder = displayOrder
                        }
                    })
                    .ToList(),
                QuestionMetadata = new ApplicationQuestionMetadataDto
                {
                    QuestionKey = question.Id,
                    QuestionSetKey = questionnaire.QuestionnaireId,
                    QuestionOrder = question.Order,
                    QuestionType = question.Type,
                    DisplayOrder = displayOrder
                },
                Validation = question.Required
                    ? new ApplicationValidationDto
                    {
                        Required = true,
                        Message = question.Name
                    }
                    : null,
                Visibility = BuildQuestionVisibility(question)
            };
        }

        private static ApplicationVisibilityDto? BuildQuestionVisibility(Question question)
        {
            if (!question.IsBranching || string.IsNullOrWhiteSpace(question.ParentQuestionId) || question.BranchAnswerIds.Count == 0)
            {
                return null;
            }

            return new ApplicationVisibilityDto
            {
                All =
                [
                    new ApplicationVisibilityRuleDto
                    {
                        Type = "fieldValue",
                        FieldId = $"question-{question.ParentQuestionId}",
                        Operator = "in",
                        Values = question.BranchAnswerIds
                    }
                ],
                OnHide = "clearAndDisable"
            };
        }

        private static string MapQuestionControlType(Question question)
        {
            return question.Type switch
            {
                "TEXT" => "textarea",
                "NUMERIC" => "number",
                "DATE" => "date",
                "MULTIPLE_CHOICE_SINGLE_SELECT" => "dropdown",
                "MULTIPLE_CHOICE_MULTI_SELECT" => "checkboxGroup",
                _ => "text"
            };
        }

        private static string MapQuestionDataType(Question question)
        {
            return question.Type switch
            {
                "NUMERIC" => "number",
                "DATE" => "date",
                "MULTIPLE_CHOICE_MULTI_SELECT" => "string[]",
                _ => "string"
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

        private static ApplicationDataSourceDto CreateLookupDataSource(string operationRef, IReadOnlyList<ApplicationQueryParameterDto>? queryParams = null)
        {
            return new ApplicationDataSourceDto
            {
                SourceMode = "list",
                Cache = true,
                Mapping = new ApplicationDataSourceMappingDto
                {
                    ValueField = "value",
                    LabelField = "label"
                },
                Transport = new ApplicationDataSourceTransportDto
                {
                    OperationRef = operationRef,
                    QueryParams = queryParams ?? []
                }
            };
        }

        private static bool IsSectionEnabled(ApplicationFormContentDto content, string sectionId)
        {
            return !TryGetSectionContent(content, sectionId, out var sectionContent) || sectionContent.Enabled != false;
        }

        private static bool HasSectionContent(ApplicationFormContentDto content, string sectionId)
        {
            return TryGetSectionContent(content, sectionId, out var sectionContent)
                && (!string.IsNullOrWhiteSpace(sectionContent.Heading) || !string.IsNullOrWhiteSpace(sectionContent.DescriptionHtml));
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
            if (content.Sections.TryGetValue(sectionId, out var resolvedContent))
            {
                sectionContent = resolvedContent;
                return true;
            }

            sectionContent = new ApplicationSectionContentDto();
            return false;
        }

        private static ApplicationFieldDto CreateField(
            string id,
            string name,
            string label,
            bool required,
            string controlType = "text",
            int? maxLength = null,
            string? autocomplete = null)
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
                Autocomplete = autocomplete,
                Validation = required
                    ? new ApplicationValidationDto
                    {
                        Required = true,
                        MaxLength = maxLength,
                        Message = label
                    }
                    : maxLength.HasValue
                        ? new ApplicationValidationDto
                        {
                            Required = false,
                            MaxLength = maxLength
                        }
                        : null
            };
        }

        private static ApplicationFieldDto CreateSelectField(string id, string name, string label, string dataSourceRef, bool required = false, string? defaultValue = null)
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
                DefaultValue = string.IsNullOrWhiteSpace(defaultValue) ? null : defaultValue,
                Validation = required
                    ? new ApplicationValidationDto
                    {
                        Required = true,
                        Message = label
                    }
                    : null
            };
        }

        private static ApplicationFieldDto CreateSelectField(string id, string name, string label, IReadOnlyList<ApplicationOptionDto> options, bool required = false, string? defaultValue = null)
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
                Options = options,
                DefaultValue = string.IsNullOrWhiteSpace(defaultValue) ? null : defaultValue,
                Validation = required
                    ? new ApplicationValidationDto
                    {
                        Required = true,
                        Message = label
                    }
                    : null
            };
        }

        private string T(string key, string fallback)
        {
            var dictionary = cultureDictionaryFactory.CreateDictionary();
            var value = dictionary[key];

            return string.IsNullOrWhiteSpace(value) || value.Equals(key, StringComparison.Ordinal)
                ? fallback
                : value;
        }

        private static T WithCulture<T>(string? locale, Func<T> action)
        {
            if (string.IsNullOrWhiteSpace(locale))
            {
                return action();
            }

            var normalized = locale.Replace('_', '-');
            using var scope = new TemporaryThreadCulture(new CultureInfo(normalized));
            return action();
        }

        private List<Questionnaire> ParseQuestionnaires(string? rawPayload)
        {
            if (string.IsNullOrWhiteSpace(rawPayload))
            {
                return [];
            }

            try
            {
                return JsonSerializer.Deserialize<List<Questionnaire>>(rawPayload, workdayRestClient.JsonOptions) ?? [];
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "Unable to parse Workday questionnaire payload for the generic application form.");
                return [];
            }
        }

        /// <summary>
        /// Resolves the dynamic Workday phone type id to pre-select on the form by matching the configured
        /// label substring against the cached phone type options. Returns null when matching is disabled or
        /// no option label matches, so the candidate is left to choose.
        /// </summary>
        private async Task<string?> ResolveDefaultPhoneTypeIdAsync(string? locale, CancellationToken ct)
        {
            var matchLabel = applyConfig.DefaultPhoneTypeLabel;

            if (string.IsNullOrWhiteSpace(matchLabel))
            {
                return null;
            }

            var phoneTypes = await lookupService.GetPhoneTypesAsync(locale, ct);

            var match = phoneTypes
                .FirstOrDefault(x => x.Value.Contains(matchLabel, StringComparison.OrdinalIgnoreCase));

            if (string.IsNullOrWhiteSpace(match.Key))
            {
                logger.LogInformation("No Workday phone type matched the configured default label '{MatchLabel}'; the phone type will not be pre-selected.", matchLabel);
                return null;
            }

            return match.Key;
        }

        private async Task<WorkdayVoluntaryDisclosureOptions> GetVoluntaryDisclosureOptionsAsync(PersonalDataCollectionSettings personalDataSettings, string? countryCode, string? locale, CancellationToken ct)
        {
            var applicantSources = MapOptions(await lookupService.GetApplicantSourcesAsync(locale, ct));

            if (!personalDataSettings.AnyEnabled)
            {
                return new WorkdayVoluntaryDisclosureOptions([], [], [], applicantSources);
            }

            var genders = personalDataSettings.Gender
                ? MapOptions(await lookupService.GetGenderTypesAsync(locale, ct))
                : [];

            var ethnicities = personalDataSettings.Ethnicity
                ? MapOptions(await lookupService.GetEthnicTypesAsync(countryCode, locale, ct))
                : [];

            var veteranStatuses = personalDataSettings.VeteranStatus
                ? MapOptions(await lookupService.GetVeteranStatusesAsync(locale, ct))
                : [];

            return new WorkdayVoluntaryDisclosureOptions(genders, ethnicities, veteranStatuses, applicantSources);
        }

        private static List<ApplicationOptionDto> MapOptions(IReadOnlyCollection<KeyValuePair<string, string>> options)
        {
            return options
                .Select(x => new ApplicationOptionDto
                {
                    Value = x.Key,
                    Label = x.Value
                })
                .ToList();
        }

        private sealed record WorkdayVoluntaryDisclosureOptions(
            IReadOnlyList<ApplicationOptionDto> Genders,
            IReadOnlyList<ApplicationOptionDto> Ethnicities,
            IReadOnlyList<ApplicationOptionDto> VeteranStatuses,
            IReadOnlyList<ApplicationOptionDto> ApplicantSources)
        {
            public static WorkdayVoluntaryDisclosureOptions Empty { get; } = new([], [], [], []);
        }
    }
}
