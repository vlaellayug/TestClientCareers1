using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Constants;
using Ph.EasyApply.Abstractions.Models;
using Umbraco.Cms.Core.Dictionary;

namespace Ph.Ats.SuccessFactors.EasyApply
{
    /// <summary>
    /// Builds the generic application form contract for SuccessFactors.
    /// </summary>
    public sealed class SuccessFactorsApplicationFormBuilder : ApplicationFormBuilderBase
    {
        private const string ProviderName = "successfactors";

        private readonly FeaturesConfig featuresConfig;
        private readonly SuccessFactorsExtraFieldsConfig extrasConfig;
        private readonly ISuccessFactorsMetadataService metadataService;
        private readonly ICultureDictionaryFactory cultureDictionaryFactory;
        private readonly ILogger<SuccessFactorsApplicationFormBuilder> logger;

        public SuccessFactorsApplicationFormBuilder(
            IOptions<FeaturesConfig> featuresConfig,
            ISuccessFactorsMetadataService metadataService,
            ICultureDictionaryFactory cultureDictionaryFactory,
            ILogger<SuccessFactorsApplicationFormBuilder> logger,
            IOptions<SuccessFactorsExtraFieldsConfig>? extrasOptions = null)
            : base(cultureDictionaryFactory)
        {
            this.featuresConfig = featuresConfig?.Value ?? throw new ArgumentNullException(nameof(featuresConfig));
            this.metadataService = metadataService ?? throw new ArgumentNullException(nameof(metadataService));
            this.cultureDictionaryFactory = cultureDictionaryFactory ?? throw new ArgumentNullException(nameof(cultureDictionaryFactory));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.extrasConfig = extrasOptions?.Value ?? new SuccessFactorsExtraFieldsConfig();
        }

        /// <summary>
        /// Builds the generic SuccessFactors form response.
        /// </summary>
        public async Task<ApplicationFormResponse> BuildAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            ArgumentNullException.ThrowIfNull(sourceData);
            ArgumentNullException.ThrowIfNull(content);

            var payload = ParsePayload(sourceData.RawQuestionnairePayload);
            var support = await ResolveFieldSupportAsync(sourceData, ct);
            var activeExtras = ResolveActiveExtras(sourceData);

            var sections = new List<ApplicationSectionDto>();

            var cvSection = BuildCvSection(content);
            if (cvSection != null)
            {
                sections.Add(cvSection);
            }

            var candidateSection = BuildCandidateSection(content, support, FieldsFor(activeExtras, SuccessFactorsSectionDefinition.Candidate));
            if (candidateSection != null)
            {
                sections.Add(candidateSection);
            }

            var jobApplicationSection = BuildJobApplicationDetailsSection(content, support, FieldsFor(activeExtras, SuccessFactorsSectionDefinition.JobApplicationDetails));
            if (jobApplicationSection != null)
            {
                sections.Add(jobApplicationSection);
            }

            var workSection = BuildWorkExperienceSection(content);
            if (workSection != null)
            {
                sections.Add(workSection);
            }

            var educationSection = BuildEducationSection(content, support);
            if (educationSection != null)
            {
                sections.Add(educationSection);
            }

            var screeningSection = BuildScreeningSection(content, payload.ScreeningQuestions);
            if (screeningSection != null)
            {
                sections.Add(screeningSection);
            }

            var dataProtectionSection = BuildDataProtectionSection(content, support, FieldsFor(activeExtras, SuccessFactorsSectionDefinition.DataProtection));
            if (dataProtectionSection != null)
            {
                sections.Add(dataProtectionSection);
            }

            return new ApplicationFormResponse
            {
                SchemaVersion = options.SchemaVersion,
                FormType = options.FormType,
                FormId = $"successfactors-{sourceData.JobId}",
                Provider = ProviderName,
                Locale = sourceData.LanguageCode ?? string.Empty,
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
                Features = BuildFeatures(payload.ScreeningQuestions.Count > 0),
                Security = new ApplicationSecurityDto
                {
                    AntiForgery = new ApplicationAntiForgeryDto
                    {
                        Required = true,
                        HeaderName = "RequestVerificationToken",
                        TokenMode = "provided"
                    }
                },
                Operations = BuildOperations(activeExtras),
                DataSources = BuildDataSources(activeExtras),
                Sections = sections
            };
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

        /// <summary>
        /// Returns the extras config when its <c>AppliesToTemplateEntities</c> filter matches the
        /// requisition's template (or is empty). When no extras apply, returns an empty config so
        /// downstream builders can iterate without null checks.
        /// </summary>
        private SuccessFactorsExtraFieldsConfig ResolveActiveExtras(ApplicationFormSourceData sourceData)
        {
            if (extrasConfig.Sections.Count == 0 && extrasConfig.Picklists.Count == 0 && extrasConfig.StaticDataSources.Count == 0)
            {
                return extrasConfig;
            }

            if (extrasConfig.AppliesToTemplateEntities.Count == 0)
            {
                return extrasConfig;
            }

            sourceData.JobAttributes.TryGetValue("templateEntityName", out var templateEntityName);
            if (!string.IsNullOrWhiteSpace(templateEntityName)
                && extrasConfig.AppliesToTemplateEntities.Contains(templateEntityName, StringComparer.OrdinalIgnoreCase))
            {
                return extrasConfig;
            }

            return new SuccessFactorsExtraFieldsConfig();
        }

        private static SuccessFactorsApplicationSourcePayload ParsePayload(string? rawPayload)
        {
            if (string.IsNullOrWhiteSpace(rawPayload))
            {
                throw new InvalidOperationException("The SuccessFactors application source did not provide a questionnaire payload.");
            }

            return JsonSerializer.Deserialize<SuccessFactorsApplicationSourcePayload>(rawPayload)
                ?? throw new InvalidOperationException("The SuccessFactors application source payload could not be parsed.");
        }

        private async Task<SuccessFactorsFieldSupport> ResolveFieldSupportAsync(ApplicationFormSourceData sourceData, CancellationToken ct)
        {
            if (sourceData.JobAttributes.TryGetValue("templateEntityName", out var templateEntityName)
                && !string.IsNullOrWhiteSpace(templateEntityName))
            {
                try
                {
                    var merged = await metadataService.GetMergedApplyFields(templateEntityName, ct);
                    if (merged.Count > 0)
                    {
                        return SuccessFactorsFieldSupport.FromMerged(merged);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to load merged SuccessFactors metadata for template {TemplateEntityName}. Falling back to core fields.", templateEntityName);
                }
            }

            try
            {
                var core = await metadataService.GetCoreApplyFields(ct);
                return SuccessFactorsFieldSupport.FromCore(core);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to load core SuccessFactors metadata. Falling back to explicit form fields only.");
                return SuccessFactorsFieldSupport.Empty();
            }
        }

        private Dictionary<string, bool> BuildFeatures(bool screeningQuestionsEnabled)
        {
            return new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
            {
                ["cvParsingEnabled"] = featuresConfig.CvParsing,
                ["questionnaireEnabled"] = screeningQuestionsEnabled,
                ["statusEnabled"] = true,
                ["picklistLookupsEnabled"] = true
            };
        }

        private static Dictionary<string, ApplicationOperationDto> BuildOperations(SuccessFactorsExtraFieldsConfig extras)
        {
            var operations = new Dictionary<string, ApplicationOperationDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["submit"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Submissions}"),
                ["status"] = CreateOperation("GET", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Status}"),
                ["lookupCountries"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/countries"),
                ["lookupSalutations"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/salutations"),
                ["lookupCandidateSources"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/candidateSources"),
                ["lookupRegions"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/regions"),
                ["lookupEducationDegrees"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/educationDegrees"),
                ["lookupEducationMajors"] = CreateOperation("POST", $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/educationMajors")
            };

            // Each tenant-configured picklist gets its own POST route keyed by its DataSourceRef so the
            // FE can request it directly. The adapter resolves the actual SAP picklist id server-side.
            foreach (var picklist in extras.Picklists)
            {
                if (string.IsNullOrWhiteSpace(picklist.DataSourceRef) || operations.ContainsKey($"lookup_{picklist.DataSourceRef}"))
                {
                    continue;
                }

                operations[$"lookup_{picklist.DataSourceRef}"] = CreateOperation(
                    "POST",
                    $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/{picklist.DataSourceRef}");
            }

            return operations;
        }

        private static Dictionary<string, ApplicationDataSourceDto> BuildDataSources(SuccessFactorsExtraFieldsConfig extras)
        {
            var dataSources = new Dictionary<string, ApplicationDataSourceDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["countries"] = CreateLookupDataSource("lookupCountries"),
                ["salutations"] = CreateLookupDataSource("lookupSalutations"),
                ["candidateSources"] = CreateLookupDataSource("lookupCandidateSources"),
                ["regions"] = new ApplicationDataSourceDto
                {
                    SourceMode = "lookup",
                    Cache = false,
                    Mapping = new ApplicationDataSourceMappingDto(),
                    Transport = new ApplicationDataSourceTransportDto
                    {
                        OperationRef = "lookupRegions",
                        QueryParams =
                        [
                            new ApplicationQueryParameterDto
                            {
                                Name = "countryCode",
                                Source = "field",
                                FieldId = "country"
                            }
                        ]
                    }
                },
                ["educationDegrees"] = CreateLookupDataSource("lookupEducationDegrees"),
                ["educationMajors"] = CreateLookupDataSource("lookupEducationMajors")
            };

            foreach (var picklist in extras.Picklists)
            {
                if (string.IsNullOrWhiteSpace(picklist.DataSourceRef) || dataSources.ContainsKey(picklist.DataSourceRef))
                {
                    continue;
                }

                var queryParams = new List<ApplicationQueryParameterDto>();
                if (!string.IsNullOrWhiteSpace(picklist.ParentFieldId))
                {
                    queryParams.Add(new ApplicationQueryParameterDto
                    {
                        Name = picklist.ParentQueryParamName,
                        Source = "field",
                        FieldId = picklist.ParentFieldId
                    });
                }

                dataSources[picklist.DataSourceRef] = new ApplicationDataSourceDto
                {
                    SourceMode = "lookup",
                    Cache = picklist.Cacheable && string.IsNullOrWhiteSpace(picklist.ParentFieldId),
                    Mapping = new ApplicationDataSourceMappingDto(),
                    Transport = new ApplicationDataSourceTransportDto
                    {
                        OperationRef = $"lookup_{picklist.DataSourceRef}",
                        QueryParams = queryParams
                    }
                };
            }

            foreach (var staticDataSource in extras.StaticDataSources)
            {
                if (string.IsNullOrWhiteSpace(staticDataSource.DataSourceRef) || dataSources.ContainsKey(staticDataSource.DataSourceRef))
                {
                    continue;
                }

                dataSources[staticDataSource.DataSourceRef] = new ApplicationDataSourceDto
                {
                    SourceMode = "static",
                    Cache = staticDataSource.Cacheable,
                    Mapping = new ApplicationDataSourceMappingDto(),
                    Options = staticDataSource.Options
                        .Where(x => !string.IsNullOrWhiteSpace(x.Value) && !string.IsNullOrWhiteSpace(x.Label))
                        .Select(x => new ApplicationOptionDto
                        {
                            Value = x.Value,
                            Label = x.Label
                        })
                        .ToList()
                };
            }

            return dataSources;
        }

        private static ApplicationSectionDto? BuildCvSection(ApplicationFormContentDto content)
        {
            if (!IsSectionEnabled(content, "cv"))
            {
                return null;
            }

            return new ApplicationSectionDto
            {
                Id = "cv",
                Heading = GetSectionHeading(content, "cv", "Your CV or Resume"),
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
                        Label = "CV / Resume",
                        Required = true,
                        FileSettings = CreateFileSettings(parseEnabled: true)
                    },
                    new ApplicationFieldDto
                    {
                        Id = "coverLetterFile",
                        Name = "coverLetterFile",
                        FieldCategory = "core",
                        ControlType = "file",
                        DataType = "file",
                        Label = "Cover Letter",
                        Required = false,
                        FileSettings = CreateFileSettings(parseEnabled: false)
                    }
                ]
            };
        }

        private static IReadOnlyList<SuccessFactorsExtraFieldDefinition> FieldsFor(SuccessFactorsExtraFieldsConfig extras, string sectionId)
        {
            return extras.Sections
                .Where(s => string.Equals(s.Section, sectionId, StringComparison.OrdinalIgnoreCase))
                .SelectMany(s => s.Fields)
                .ToList();
        }

        // Canonical render weights for the metadata-driven core candidate fields. Spread by 100 so
        // configured extras can be slotted between them via SuccessFactorsExtraFieldDefinition.Order
        // (e.g. address2 = 650 sits between addressLine1 = 600 and city = 700).
        private const int CoreSalutationOrder = 100;
        private const int CoreFirstNameOrder = 200;
        private const int CoreLastNameOrder = 300;
        private const int CoreEmailOrder = 400;
        private const int CorePhoneOrder = 500;
        private const int CoreAddressLine1Order = 600;
        private const int CoreCityOrder = 700;
        private const int CoreCountryOrder = 800;
        private const int CoreRegionOrder = 900;
        private const int CorePostCodeOrder = 1000;
        private const int CoreCandidateSourceOrder = 1100;
        private const int CoreFormerEmployeeOrder = 1200;

        // Extras without an explicit Order keep their legacy behaviour: rendered after every core
        // field, in declaration order. The base sits well above the highest core weight.
        private const int ExtraDefaultOrderBase = 100000;

        private ApplicationSectionDto? BuildCandidateSection(ApplicationFormContentDto content, SuccessFactorsFieldSupport support, IReadOnlyList<SuccessFactorsExtraFieldDefinition> extraFields)
        {
            if (!IsSectionEnabled(content, "candidate"))
            {
                return null;
            }

            var fields = new List<OrderedField>();

            if (support.Supports("salutation"))
            {
                fields.Add(new(CoreSalutationOrder, CreateLookupField("salutation", "salutation", support.LabelFor("salutation", "Title"), "salutations", support.Required("salutation"))));
            }

            fields.Add(new(CoreFirstNameOrder, CreateField("firstName", "firstName", support.LabelFor("firstName", "First Name"), true, autocomplete: "given-name")));
            fields.Add(new(CoreLastNameOrder, CreateField("lastName", "lastName", support.LabelFor("lastName", "Last Name"), true, autocomplete: "family-name")));
            fields.Add(new(CoreEmailOrder, CreateField("emailAddress", "emailAddress", support.LabelFor("contactEmail", "Email Address"), true, controlType: "email", autocomplete: "email")));

            if (support.Supports("cellPhone"))
            {
                fields.Add(new(CorePhoneOrder, CreatePhoneField(support.LabelFor("cellPhone", "Phone Number"), support.Required("cellPhone"))));
            }

            if (support.Supports("address"))
            {
                fields.Add(new(CoreAddressLine1Order, CreateField("addressLine1", "addressLine1", support.LabelFor("address", "Address"), support.Required("address"), autocomplete: "address-line1")));
            }

            if (support.Supports("city"))
            {
                fields.Add(new(CoreCityOrder, CreateField("city", "city", support.LabelFor("city", "City"), support.Required("city"), autocomplete: "address-level2")));
            }

            fields.Add(new(CoreCountryOrder, CreateLookupField("country", "country", support.LabelFor("countryCode", "Country"), "countries", true)));

            if (support.Supports("state"))
            {
                fields.Add(new(CoreRegionOrder, CreateLookupField("regionCode", "regionCode", support.LabelFor("state", "State / Region"), "regions", support.Required("state"))));
            }

            if (support.Supports("zip"))
            {
                fields.Add(new(CorePostCodeOrder, CreateField("postCode", "postCode", support.LabelFor("zip", "Postcode"), support.Required("zip"), autocomplete: "postal-code")));
            }

            if (support.Supports("candidateSource"))
            {
                fields.Add(new(CoreCandidateSourceOrder, CreateLookupField("candidateSource", "candidateSource", support.LabelFor("candidateSource", "How did you hear about us?"), "candidateSources", support.Required("candidateSource"))));
            }

            if (support.Supports("formerEmployee"))
            {
                fields.Add(new(CoreFormerEmployeeOrder, new ApplicationFieldDto
                {
                    Id = "formerEmployee",
                    Name = "formerEmployee",
                    FieldCategory = "core",
                    ControlType = "checkbox",
                    DataType = "boolean",
                    Label = support.LabelFor("formerEmployee", "Former Employee"),
                    Required = false
                }));
            }

            AppendExtras(fields, support, extraFields);

            return fields.Count == 0
                ? null
                : new ApplicationSectionDto
                {
                    Id = "candidate",
                    Heading = GetSectionHeading(content, "candidate", "Your Personal Information"),
                    DescriptionHtml = GetSectionDescription(content, "candidate"),
                    Step = new ApplicationStepDto { Order = 20, Optional = false, RemoveIfEmpty = false },
                    Elements = OrderFields(fields)
                };
        }

        private ApplicationSectionDto? BuildJobApplicationDetailsSection(ApplicationFormContentDto content, SuccessFactorsFieldSupport support, IReadOnlyList<SuccessFactorsExtraFieldDefinition> extraFields)
        {
            // Driven entirely by the configured jobApplicationDetails section. Sits between
            // candidate (Order=20) and work experience (Order=30) so submission-only fields
            // like ethnicity / EEO / criminalConviction render in their own logical group.
            if (extraFields.Count == 0 || !IsSectionEnabled(content, "jobApplicationDetails"))
            {
                return null;
            }

            var fields = new List<OrderedField>();
            AppendExtras(fields, support, extraFields);

            return fields.Count == 0
                ? null
                : new ApplicationSectionDto
                {
                    Id = "jobApplicationDetails",
                    Heading = GetSectionHeading(content, "jobApplicationDetails", "Application Details"),
                    DescriptionHtml = GetSectionDescription(content, "jobApplicationDetails"),
                    Step = new ApplicationStepDto { Order = 25, Optional = false, RemoveIfEmpty = false },
                    Elements = OrderFields(fields)
                };
        }

        private void AppendExtras(List<OrderedField> fields, SuccessFactorsFieldSupport support, IReadOnlyList<SuccessFactorsExtraFieldDefinition> extraFields)
        {
            var sequence = 0;
            foreach (var def in extraFields)
            {
                if (def.RequireSapMetadataSupport && !support.Supports(def.SapField))
                {
                    if (support.Required(def.SapField))
                    {
                        logger.LogWarning(
                            "SAP merged metadata reports field '{SapField}' as required but no extra-field config covers it for FieldId '{FieldId}'.",
                            def.SapField, def.FieldId);
                    }
                    continue;
                }

                // Explicit Order interleaves the extra with the core fields; without it the field
                // keeps the legacy position after all core fields, in declaration order.
                var order = def.Order ?? ExtraDefaultOrderBase + sequence;
                fields.Add(new OrderedField(order, BuildExtraField(def, support)));
                sequence++;
            }
        }

        /// <summary>
        /// Stable-sorts the section's fields by their render weight and projects out the DTOs.
        /// Fields sharing a weight keep insertion order.
        /// </summary>
        private static List<ApplicationFieldDto> OrderFields(List<OrderedField> fields)
        {
            return fields
                .Select((entry, index) => (entry, index))
                .OrderBy(x => x.entry.Order)
                .ThenBy(x => x.index)
                .Select(x => x.entry.Field)
                .ToList();
        }

        private readonly record struct OrderedField(int Order, ApplicationFieldDto Field);

        private static ApplicationFieldDto BuildExtraField(SuccessFactorsExtraFieldDefinition def, SuccessFactorsFieldSupport support)
        {
            var label = support.LabelFor(def.SapField, def.Label ?? def.FieldId);
            var required = def.Required || support.Required(def.SapField);

            // SuccessFactors-specific submission mapping (sfField, wrap, stage,
            // navEntity, constantValue) is deliberately NOT exposed on the form
            // contract. The submission mapper re-reads the field definition from
            // SuccessFactorsExtraFieldsConfig on the way back in (matched by FieldId),
            // so the front end never needs to know about SAP OData shapes.

            ApplicationVisibilityDto? visibility = null;
            if (def.VisibleWhen != null && !string.IsNullOrWhiteSpace(def.VisibleWhen.FieldId))
            {
                visibility = new ApplicationVisibilityDto
                {
                    Any = new List<ApplicationVisibilityRuleDto>
                    {
                        new()
                        {
                            Type = "fieldValue",
                            FieldId = def.VisibleWhen.FieldId,
                            Operator = def.VisibleWhen.Operator,
                            Value = def.VisibleWhen.Value,
                            Values = def.VisibleWhen.Values ?? new List<string>()
                        }
                    }
                };
            }

            return new ApplicationFieldDto
            {
                Id = def.FieldId,
                Name = def.FieldId,
                FieldCategory = "extra",
                ControlType = def.ControlType,
                DataType = def.DataType,
                Label = label,
                Required = required,
                MaxLength = def.MaxLength,
                DataSourceRef = def.DataSourceRef,
                Visibility = visibility
            };
        }

        private static ApplicationSectionDto? BuildWorkExperienceSection(ApplicationFormContentDto content)
        {
            if (!IsSectionEnabled(content, "workExperience"))
            {
                return null;
            }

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
                    CreateField("jobTitle", "jobTitle", "Job Title", false),
                    CreateField("company", "company", "Company", false),
                    CreateField("from", "from", "From Date", false, controlType: "date", dataType: "date"),
                    CreateField("to", "to", "To Date", false, controlType: "date", dataType: "date"),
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

        private static ApplicationSectionDto? BuildEducationSection(ApplicationFormContentDto content, SuccessFactorsFieldSupport support)
        {
            if (!IsSectionEnabled(content, "educationExperience"))
            {
                return null;
            }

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
                    CreateField("schoolName", "schoolName", "School Name", false),
                    CreateLookupField("degree", "degree", support.LabelFor("degree", "Degree"), "educationDegrees", false),
                    CreateLookupField("major", "major", support.LabelFor("major", "Major"), "educationMajors", false),
                    CreateField("from", "from", "From Date", false, controlType: "date", dataType: "date"),
                    CreateField("to", "to", "To Date", false, controlType: "date", dataType: "date")
                ]
            };
        }

        private static ApplicationSectionDto? BuildScreeningSection(ApplicationFormContentDto content, IReadOnlyList<ScreeningQuestion> questions)
        {
            if (questions.Count == 0)
            {
                return null;
            }

            var orderedQuestions = questions
                .Where(question => !string.IsNullOrWhiteSpace(question.QuestionId))
                .OrderBy(question => ParseOrder(question.Order))
                .ToList();

            var duplicateQuestionIds = orderedQuestions
                .GroupBy(question => question.QuestionId, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var duplicateOccurrences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var fields = orderedQuestions
                .Select(question =>
                {
                    int? occurrence = null;
                    if (duplicateQuestionIds.Contains(question.QuestionId))
                    {
                        occurrence = duplicateOccurrences.GetValueOrDefault(question.QuestionId) + 1;
                        duplicateOccurrences[question.QuestionId] = occurrence.Value;
                    }

                    return BuildScreeningField(question, occurrence);
                })
                .ToList();

            return fields.Count == 0
                ? null
                : new ApplicationSectionDto
                {
                    Id = "screening",
                    Heading = GetSectionHeading(content, "screening", "Application Questions"),
                    DescriptionHtml = GetSectionDescription(content, "screening"),
                    Step = new ApplicationStepDto { Order = 50, Optional = true, RemoveIfEmpty = true },
                    Elements = fields
                };
        }

        private static ApplicationFieldDto BuildScreeningField(ScreeningQuestion question, int? occurrence)
        {
            var (controlType, dataType) = ResolveQuestionType(question);
            var fieldId = occurrence.HasValue
                ? $"question-{question.QuestionId}-{occurrence.Value.ToString(CultureInfo.InvariantCulture)}"
                : $"question-{question.QuestionId}";
            var questionKey = occurrence.HasValue ? fieldId : question.QuestionId;

            return new ApplicationFieldDto
            {
                Id = fieldId,
                Name = fieldId,
                FieldCategory = "question",
                ControlType = controlType,
                DataType = dataType,
                Label = question.QuestionName,
                Required = question.Required,
                MaxLength = int.TryParse(question.MaxLength, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxLength) ? maxLength : null,
                DescriptionHtml = question.QuestionDescription,
                Options = BuildQuestionOptions(question, questionKey),
                QuestionMetadata = new ApplicationQuestionMetadataDto
                {
                    QuestionKey = questionKey,
                    QuestionOrder = question.Order,
                    QuestionType = question.QuestionType,
                    DisplayOrder = ParseOrder(question.Order)
                }
            };
        }

        private static List<ApplicationOptionDto> BuildQuestionOptions(ScreeningQuestion question, string questionKey)
        {
            if (question.Choices?.Results is not { Count: > 0 } choices)
            {
                return [];
            }

            var orderedChoices = choices
                .Where(choice => !string.IsNullOrWhiteSpace(choice.OptionLabel))
                .ToList();
            var duplicateOptionIds = orderedChoices
                .Where(choice => !string.IsNullOrWhiteSpace(choice.OptionId))
                .GroupBy(choice => choice.OptionId, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            return orderedChoices
                .Select((choice, index) => new ApplicationOptionDto
                {
                    Value = choice.OptionLabel!,
                    Label = choice.OptionLabel!,
                    QuestionMetadata = new ApplicationQuestionMetadataDto
                    {
                        QuestionKey = questionKey,
                        QuestionOrder = question.Order,
                        QuestionType = question.QuestionType,
                        OptionKey = duplicateOptionIds.Contains(choice.OptionId)
                            ? $"{questionKey}-{(index + 1).ToString(CultureInfo.InvariantCulture)}"
                            : choice.OptionId,
                        DisplayOrder = ParseOrder(question.Order)
                    }
                })
                .ToList();
        }

        private static (string ControlType, string DataType) ResolveQuestionType(ScreeningQuestion question)
        {
            var normalized = question.QuestionType?.Trim().ToUpperInvariant();
            return normalized switch
            {
                "QUESTION_MULTI_CHOICE" => ("select", "string"),
                "QUESTION_RATING" => ("select", "string"),
                "QUESTION_NUMERIC" => ("number", "number"),
                _ => ("textarea", "string")
            };
        }

        private ApplicationSectionDto? BuildDataProtectionSection(ApplicationFormContentDto content, SuccessFactorsFieldSupport support, IReadOnlyList<SuccessFactorsExtraFieldDefinition> extraFields)
        {
            if (!IsSectionEnabled(content, "dataProtection"))
            {
                return null;
            }

            var elements = new List<OrderedField>();
            AppendExtras(elements, support, extraFields);

            // GDPR consent always renders last in the section, after any configured extras.
            elements.Add(new OrderedField(int.MaxValue, new ApplicationFieldDto
            {
                Id = "gdprConsent",
                Name = "gdprConsent",
                FieldCategory = "system",
                ControlType = "checkbox",
                DataType = "boolean",
                Label = content.DataProtectionConsentLabel ?? "I agree to the data protection statement.",
                Required = true
            }));

            return new ApplicationSectionDto
            {
                Id = "dataProtection",
                Heading = GetSectionHeading(content, "dataProtection", "Data Protection"),
                DescriptionHtml = GetSectionDescription(content, "dataProtection"),
                Step = new ApplicationStepDto { Order = 60, Optional = false, RemoveIfEmpty = false },
                Elements = OrderFields(elements)
            };
        }

        private static ApplicationFieldDto CreateField(
            string id,
            string name,
            string label,
            bool required,
            string controlType = "text",
            string dataType = "string",
            string? autocomplete = null)
        {
            return new ApplicationFieldDto
            {
                Id = id,
                Name = name,
                FieldCategory = "core",
                ControlType = controlType,
                DataType = dataType,
                Label = label,
                Required = required,
                Autocomplete = autocomplete,
                Validation = required ? new ApplicationValidationDto { Required = true } : null
            };
        }

        private ApplicationFieldDto CreatePhoneField(string label, bool required)
        {
            return new ApplicationFieldDto
            {
                Id = "phoneNumber",
                Name = "phoneNumber",
                FieldCategory = "core",
                ControlType = "tel",
                DataType = "string",
                Label = label,
                Required = required,
                Autocomplete = "tel",
                Validation = new ApplicationValidationDto
                {
                    Required = required,
                    MinLength = 5,
                    MaxLength = 20,
                    Pattern = DefaultPhonePattern,
                    Message = GetLocalizedText("Enter a valid phone number.", "Enter a valid phone number.")
                }
            };
        }

        private static ApplicationFieldDto CreateLookupField(string id, string name, string label, string dataSourceRef, bool required)
        {
            return new ApplicationFieldDto
            {
                Id = id,
                Name = name,
                FieldCategory = "core",
                ControlType = "select",
                DataType = "string",
                Label = label,
                Required = required,
                DataSourceRef = dataSourceRef,
                Validation = required ? new ApplicationValidationDto { Required = true } : null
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

        private static ApplicationFileSettingsDto CreateFileSettings(bool parseEnabled)
        {
            // Happydance policy: accept modern PDF and DOCX only. Classic .doc / .rtf / .txt
            // are deliberately excluded, mirroring the iCIMS form builder's CV constraints.
            return new ApplicationFileSettingsDto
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
                ParseEnabled = parseEnabled
            };
        }

        private static bool IsSectionEnabled(ApplicationFormContentDto content, string sectionId)
        {
            return !content.Sections.TryGetValue(sectionId, out var section) || section.Enabled != false;
        }

        private static string GetSectionHeading(ApplicationFormContentDto content, string sectionId, string fallback)
        {
            return content.Sections.TryGetValue(sectionId, out var section) && !string.IsNullOrWhiteSpace(section.Heading)
                ? section.Heading
                : fallback;
        }

        private static string? GetSectionDescription(ApplicationFormContentDto content, string sectionId)
        {
            return content.Sections.TryGetValue(sectionId, out var section) ? section.DescriptionHtml : null;
        }

        private static int? ParseOrder(string? order)
        {
            return int.TryParse(order, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;
        }

        private string T(string key, string fallback)
        {
            var dictionary = cultureDictionaryFactory.CreateDictionary();
            var value = dictionary[key];

            return string.IsNullOrWhiteSpace(value) || value.Equals(key, StringComparison.Ordinal)
                ? fallback
                : value;
        }

        private sealed class SuccessFactorsFieldSupport
        {
            // SAP marks standard fields that should never surface on a careers form by prefixing
            // their label with "Hidden -" (e.g. "Hidden - standard state field"). SAP cannot set
            // these fields' `viewable` flag to false, so the label prefix is the only reliable
            // signal. Treat such fields as unsupported so the form builder skips them.
            private const string HiddenLabelPrefix = "Hidden -";

            private readonly Dictionary<string, SupportDefinition> definitions;

            private SuccessFactorsFieldSupport(Dictionary<string, SupportDefinition> definitions)
            {
                this.definitions = definitions;
            }

            public static SuccessFactorsFieldSupport FromMerged(IEnumerable<CombinedApplyField> fields)
            {
                return new SuccessFactorsFieldSupport(fields.ToDictionary(
                    x => x.Name,
                    x => new SupportDefinition(x.Creatable, x.Creatable && (x.TemplateRequired || x.ApplicationRequired), x.Label),
                    StringComparer.OrdinalIgnoreCase));
            }

            public static SuccessFactorsFieldSupport FromCore(IEnumerable<CoreApplyField> fields)
            {
                // Required only when the field is creatable and required across every template
                // (AlwaysRequired). The core path is a fallback used when a specific template
                // could not be resolved, so it must still surface SAP-required fields rather than
                // emitting everything as optional.
                return new SuccessFactorsFieldSupport(fields.ToDictionary(
                    x => x.Name,
                    x => new SupportDefinition(x.EverCreatable, x.EverCreatable && x.AlwaysRequired, x.Label),
                    StringComparer.OrdinalIgnoreCase));
            }

            public static SuccessFactorsFieldSupport Empty()
            {
                return new SuccessFactorsFieldSupport(new Dictionary<string, SupportDefinition>(StringComparer.OrdinalIgnoreCase));
            }

            public bool Supports(string sapFieldName)
            {
                return definitions.TryGetValue(sapFieldName, out var definition)
                    && definition.Supported
                    && !IsHidden(definition);
            }

            private static bool IsHidden(SupportDefinition definition)
            {
                return !string.IsNullOrWhiteSpace(definition.Label)
                    && definition.Label!.TrimStart().StartsWith(HiddenLabelPrefix, StringComparison.OrdinalIgnoreCase);
            }

            public bool Required(string sapFieldName)
            {
                return definitions.TryGetValue(sapFieldName, out var definition) && definition.Required;
            }

            public string LabelFor(string sapFieldName, string fallback)
            {
                return definitions.TryGetValue(sapFieldName, out var definition) && !string.IsNullOrWhiteSpace(definition.Label)
                    ? definition.Label!
                    : fallback;
            }

            private sealed record SupportDefinition(bool Supported, bool Required, string? Label);
        }
    }
}
