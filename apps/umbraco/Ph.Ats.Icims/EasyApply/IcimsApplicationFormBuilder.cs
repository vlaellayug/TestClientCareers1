using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Icims.Config;
using Ph.Ats.Icims.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Constants;
using Ph.EasyApply.Abstractions.Models;
using Umbraco.Cms.Core.Dictionary;

namespace Ph.Ats.Icims.EasyApply
{
    /// <summary>
    /// Builds the generic application form contract for iCIMS.
    /// </summary>
    /// <remarks>
    /// iCIMS does not expose a per-requisition questionnaire API, so the form schema is
    /// driven entirely by <see cref="IcimsEasyApplyConfig.ExtraFields"/>. Conditional
    /// sections are evaluated against the resolved job's <c>JobAttributes</c> (primary
    /// country code, employee-class id, etc.) so US sponsorship + Brazil intern fields
    /// only surface on the jobs that need them.
    /// </remarks>
    public sealed class IcimsApplicationFormBuilder : ApplicationFormBuilderBase
    {
        private const string ProviderName = "icims";

        private readonly IcimsEasyApplyConfig easyApplyConfig;
        private readonly FeaturesConfig featuresConfig;
        private readonly ILogger<IcimsApplicationFormBuilder> logger;

        public IcimsApplicationFormBuilder(
            ICultureDictionaryFactory cultureDictionaryFactory,
            IOptions<IcimsEasyApplyConfig> easyApplyOptions,
            IOptions<FeaturesConfig> featuresOptions,
            ILogger<IcimsApplicationFormBuilder> logger)
            : base(cultureDictionaryFactory)
        {
            this.easyApplyConfig = easyApplyOptions?.Value ?? throw new ArgumentNullException(nameof(easyApplyOptions));
            this.featuresConfig = featuresOptions?.Value ?? throw new ArgumentNullException(nameof(featuresOptions));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public Task<ApplicationFormResponse> BuildAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            ArgumentNullException.ThrowIfNull(sourceData);
            ArgumentNullException.ThrowIfNull(content);

            var extras = easyApplyConfig.ExtraFields;

            var sections = new List<ApplicationSectionDto>();

            var cvSection = BuildCvSection(content);
            if (cvSection != null) sections.Add(cvSection);

            // Walk the configured sections in order. A section is skipped when its
            // Match predicates don't all evaluate true against the job's attributes
            // (i.e. it's a conditional section that doesn't apply to this job).
            // Data protection is special: the built-in gdprConsent checkbox is always
            // appended, even when no extra fields are configured for that section, so
            // we hand-off to BuildDataProtectionSection below.
            IcimsSectionDefinition? dataProtectionDef = null;

            foreach (var sectionDef in extras.Sections)
            {
                if (string.IsNullOrWhiteSpace(sectionDef.Section)) continue;
                if (!IcimsJobConditionEvaluator.Matches(sectionDef.Match, sourceData.JobAttributes)) continue;

                if (string.Equals(sectionDef.Section, IcimsSectionDefinition.DataProtection, StringComparison.OrdinalIgnoreCase))
                {
                    dataProtectionDef = sectionDef;
                    continue;
                }

                var dto = BuildFieldSection(content, sectionDef);
                if (dto != null) sections.Add(dto);
            }

            var dataProtectionSection = BuildDataProtectionSection(content, dataProtectionDef);
            if (dataProtectionSection != null) sections.Add(dataProtectionSection);

            // Final ordering pass: respect each section's Step.Order so config-declared
            // ordering (built-in defaults, or per-section Order overrides) wins over
            // declaration order.
            sections.Sort((a, b) => (a.Step?.Order ?? int.MaxValue).CompareTo(b.Step?.Order ?? int.MaxValue));

            var response = new ApplicationFormResponse
            {
                SchemaVersion = options.SchemaVersion,
                FormType = options.FormType,
                FormId = $"icims-{sourceData.JobId}",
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
                IntroContent = new ApplicationIntroContentDto
                {
                    Heading = content.IntroHeading,
                    ContentHtml = content.IntroContentHtml
                },
                AlreadyAppliedContent = new ApplicationAlreadyAppliedContentDto
                {
                    Heading = content.AlreadyAppliedAlert,
                    ContentHtml = content.AlreadyAppliedCopyHtml
                },
                Features = BuildFeatures(),
                Security = new ApplicationSecurityDto
                {
                    AntiForgery = new ApplicationAntiForgeryDto
                    {
                        Required = true,
                        HeaderName = "RequestVerificationToken",
                        TokenMode = "provided"
                    }
                },
                Operations = BuildOperations(extras),
                DataSources = BuildDataSources(extras),
                Sections = sections
            };

            return Task.FromResult(response);
        }

        private IReadOnlyDictionary<string, bool> BuildFeatures()
        {
            return new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
            {
                ["cvParsingEnabled"] = featuresConfig.CvParsing,
                ["questionnaireEnabled"] = false,
                ["statusEnabled"] = false,
                ["picklistLookupsEnabled"] = easyApplyConfig.ExtraFields.Picklists.Count > 0
            };
        }

        private static IReadOnlyDictionary<string, ApplicationOperationDto> BuildOperations(IcimsExtraFieldsConfig extras)
        {
            var operations = new Dictionary<string, ApplicationOperationDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["submit"] = new ApplicationOperationDto
                {
                    Method = "POST",
                    Url = $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Submissions}",
                    Enabled = true
                },
                ["status"] = new ApplicationOperationDto
                {
                    Method = "GET",
                    Url = $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Status}",
                    Enabled = false
                }
            };

            foreach (var picklist in extras.Picklists)
            {
                if (string.IsNullOrWhiteSpace(picklist.DataSourceRef)) continue;
                var key = $"lookup_{picklist.DataSourceRef}";
                if (operations.ContainsKey(key)) continue;
                operations[key] = new ApplicationOperationDto
                {
                    Method = "POST",
                    Url = $"{ApplicationApiRoutePaths.ApplicationBase}/{ApplicationApiRoutePaths.Lookups}/{picklist.DataSourceRef}",
                    Enabled = true
                };
            }

            return operations;
        }

        private static IReadOnlyDictionary<string, ApplicationDataSourceDto> BuildDataSources(IcimsExtraFieldsConfig extras)
        {
            var dataSources = new Dictionary<string, ApplicationDataSourceDto>(StringComparer.OrdinalIgnoreCase);

            foreach (var picklist in extras.Picklists)
            {
                if (string.IsNullOrWhiteSpace(picklist.DataSourceRef) || dataSources.ContainsKey(picklist.DataSourceRef))
                {
                    continue;
                }

                dataSources[picklist.DataSourceRef] = new ApplicationDataSourceDto
                {
                    SourceMode = "lookup",
                    Cache = picklist.Cacheable,
                    Mapping = new ApplicationDataSourceMappingDto(),
                    Transport = new ApplicationDataSourceTransportDto
                    {
                        OperationRef = $"lookup_{picklist.DataSourceRef}"
                    }
                };
            }

            foreach (var staticDs in extras.StaticDataSources)
            {
                if (string.IsNullOrWhiteSpace(staticDs.DataSourceRef) || dataSources.ContainsKey(staticDs.DataSourceRef))
                {
                    continue;
                }

                dataSources[staticDs.DataSourceRef] = new ApplicationDataSourceDto
                {
                    SourceMode = "static",
                    Cache = staticDs.Cacheable,
                    Mapping = new ApplicationDataSourceMappingDto(),
                    Options = staticDs.Options
                        .Where(o => !string.IsNullOrWhiteSpace(o.Value) && !string.IsNullOrWhiteSpace(o.Label))
                        .Select(o => new ApplicationOptionDto { Value = o.Value, Label = o.Label })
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
                        FileSettings = new ApplicationFileSettingsDto
                        {
                            // .doc / application/msword (classic binary Word) is deliberately excluded —
                            // we only accept modern PDF and DOCX uploads. iCIMS' /resume/binary endpoint
                            // documents .pdf/.doc/.docx but Happydance policy is "no classic Word".
                            AcceptedExtensions = [".pdf", ".docx"],
                            AcceptedMimeTypes =
                            [
                                "application/pdf",
                                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                            ],
                            MaxFileSizeMb = 10,
                            MaxFiles = 1,
                            InputMode = "file",
                            ParseEnabled = true
                        }
                    }
                ]
            };
        }

        /// <summary>
        /// Builds the <see cref="ApplicationSectionDto"/> for a single configured
        /// section. Returns null when the section is disabled in Umbraco or has no
        /// fields to render.
        /// </summary>
        private ApplicationSectionDto? BuildFieldSection(ApplicationFormContentDto content, IcimsSectionDefinition sectionDef)
        {
            if (!IsSectionEnabled(content, sectionDef.Section))
            {
                return null;
            }

            var elements = sectionDef.Fields.Select(BuildField).ToList();
            if (elements.Count == 0)
            {
                return null;
            }

            var (order, removeIfEmpty) = ResolveSectionOrdering(sectionDef);

            return new ApplicationSectionDto
            {
                Id = sectionDef.Section,
                Heading = GetSectionHeading(content, sectionDef.Section, DefaultSectionHeading(sectionDef.Section)),
                DescriptionHtml = GetSectionDescription(content, sectionDef.Section),
                Step = new ApplicationStepDto { Order = order, Optional = false, RemoveIfEmpty = removeIfEmpty },
                Elements = elements
            };
        }

        /// <summary>
        /// Resolves the (Order, RemoveIfEmpty) pair for a section. Per-section
        /// <see cref="IcimsSectionDefinition.Order"/> wins; falls back to canonical
        /// defaults for the built-in section ids, then to a far-back default so
        /// unknown ids still render predictably.
        /// </summary>
        private static (int Order, bool RemoveIfEmpty) ResolveSectionOrdering(IcimsSectionDefinition sectionDef)
        {
            if (sectionDef.Order is { } configured)
            {
                return (configured, RemoveIfEmpty: sectionDef.Match.Count > 0);
            }

            return sectionDef.Section switch
            {
                IcimsSectionDefinition.Candidate => (20, false),
                IcimsSectionDefinition.Screening => (30, true),
                IcimsSectionDefinition.VoluntaryDisclosures => (60, true),
                IcimsSectionDefinition.DataProtection => (70, false),
                _ => (1000, RemoveIfEmpty: sectionDef.Match.Count > 0)
            };
        }

        private static string DefaultSectionHeading(string sectionId) => sectionId switch
        {
            IcimsSectionDefinition.Candidate => "Your Information",
            IcimsSectionDefinition.Screening => "Application Questions",
            IcimsSectionDefinition.VoluntaryDisclosures => "Voluntary Disclosures",
            IcimsSectionDefinition.DataProtection => "Data Protection",
            _ => sectionId
        };

        private ApplicationSectionDto? BuildDataProtectionSection(ApplicationFormContentDto content, IcimsSectionDefinition? sectionDef)
        {
            if (!IsSectionEnabled(content, IcimsSectionDefinition.DataProtection))
            {
                return null;
            }

            var extraFields = sectionDef?.Fields ?? new List<IcimsExtraFieldDefinition>();

            var elements = new List<ApplicationFieldDto>();
            if (extraFields.Count > 0)
            {
                elements.AddRange(extraFields.Select(BuildField));
            }

            elements.Add(new ApplicationFieldDto
            {
                Id = "gdprConsent",
                Name = "gdprConsent",
                FieldCategory = "system",
                ControlType = "checkbox",
                DataType = "boolean",
                Label = content.DataProtectionConsentLabel ?? "I agree to the data privacy statement.",
                Required = true
            });

            var order = sectionDef?.Order ?? 70;

            return new ApplicationSectionDto
            {
                Id = IcimsSectionDefinition.DataProtection,
                Heading = GetSectionHeading(content, IcimsSectionDefinition.DataProtection, "Data Protection"),
                DescriptionHtml = GetSectionDescription(content, IcimsSectionDefinition.DataProtection),
                Step = new ApplicationStepDto { Order = order, Optional = false, RemoveIfEmpty = false },
                Elements = elements
            };
        }

        private ApplicationFieldDto BuildField(IcimsExtraFieldDefinition def)
        {
            if (string.IsNullOrWhiteSpace(def.Label) && string.Equals(def.ControlType, "select", StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning("iCIMS Easy Apply field '{FieldId}' is a select but has no Label — the FE will render a blank picker.", def.FieldId);
            }

            if (string.Equals(def.ControlType, "select", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(def.DataSourceRef)
                && def.Options.Count == 0)
            {
                logger.LogWarning("iCIMS Easy Apply field '{FieldId}' is a select but has no inline Options or DataSourceRef — the FE will render an empty dropdown until option IDs are filled in.", def.FieldId);
            }

            // iCIMS-specific submission mapping (icimsField, wrap, stage, constantValue)
            // is deliberately NOT exposed on the form contract. The submission mapper
            // re-reads the field definition from IcimsEasyApplyConfig on the way back in
            // (matched by FieldId), so the front end never needs to know about iCIMS
            // payload shapes.

            ApplicationVisibilityDto? visibility = null;
            if (def.VisibleWhen is { } visible && !string.IsNullOrWhiteSpace(visible.FieldId))
            {
                // Canonical contract vocabulary (per Ph.EasyApply.Abstractions/form-render.md):
                // "hasValue" maps to the dedicated fieldHasAnyValue rule type; everything else
                // is a fieldValue comparison using the equals / notEquals / in / notIn operators.
                var rule = string.Equals(visible.Operator, "hasValue", StringComparison.OrdinalIgnoreCase)
                    ? new ApplicationVisibilityRuleDto
                    {
                        Type = "fieldHasAnyValue",
                        FieldId = visible.FieldId
                    }
                    : new ApplicationVisibilityRuleDto
                    {
                        Type = "fieldValue",
                        FieldId = visible.FieldId,
                        Operator = visible.Operator,
                        Value = visible.Value,
                        Values = visible.Values ?? new List<string>()
                    };

                visibility = new ApplicationVisibilityDto
                {
                    Any = new List<ApplicationVisibilityRuleDto> { rule }
                };
            }

            return new ApplicationFieldDto
            {
                Id = def.FieldId,
                Name = def.FieldId,
                FieldCategory = "core",
                ControlType = def.ControlType,
                DataType = def.DataType,
                Label = def.Label,
                Required = def.Required,
                MaxLength = def.MaxLength,
                DataSourceRef = def.DataSourceRef,
                Options = def.Options
                    .Where(o => !string.IsNullOrWhiteSpace(o.Value) && !string.IsNullOrWhiteSpace(o.Label))
                    .Select(o => new ApplicationOptionDto { Value = o.Value, Label = o.Label })
                    .ToList(),
                Visibility = visibility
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
    }
}
