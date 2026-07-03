using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.EasyApply;
using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Umbraco.Cms.Core.Dictionary;

namespace Ph.Ats.SuccessFactors.Tests
{
    [TestClass]
    public class SuccessFactorsApplicationFormBuilderTests
    {
        [TestMethod]
        public async Task BuildAsync_EmitsStableFieldsAndScreeningMetadata()
        {
            var builder = new SuccessFactorsApplicationFormBuilder(
                Options.Create(new FeaturesConfig { CvParsing = true }),
                new FakeMetadataService(),
                CreateDictionaryFactory(),
                NullLogger<SuccessFactorsApplicationFormBuilder>.Instance);

            var response = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    JobId = "3140",
                    Reference = "REF-3140",
                    Title = "Driver",
                    LanguageCode = "en-GB",
                    RawQuestionnairePayload = JsonSerializer.Serialize(new SuccessFactorsApplicationSourcePayload
                    {
                        Job = new JobRequisition
                        {
                            JobReqId = "3140",
                            Country = "GB",
                            Deleted = "Not Deleted",
                            Status = "Open"
                        },
                        ScreeningQuestions =
                        [
                            new ScreeningQuestion
                            {
                                QuestionId = "10",
                                Order = "7",
                                QuestionName = "Can you work weekends?",
                                QuestionType = "QUESTION_MULTI_CHOICE",
                                Required = true,
                                Choices = new SapListWrapper<ScreeningChoice>
                                {
                                    Results =
                                    [
                                        new ScreeningChoice { OptionId = "1", OptionLabel = "Yes" }
                                    ]
                                }
                            }
                        ]
                    }),
                    JobAttributes = new Dictionary<string, string?>
                    {
                        ["templateEntityName"] = "JobAppTemplate_242"
                    }
                },
                new ApplicationFormContentDto
                {
                    DataProtectionConsentLabel = "I agree",
                    Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                },
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            var candidateSection = response.Sections.Single(x => x.Id == "candidate");
            Assert.Contains(x => x.Id == "firstName", candidateSection.Elements);
            Assert.Contains(x => x.Id == "country" && x.DataSourceRef == "countries", candidateSection.Elements);
            Assert.Contains(x => x.Id == "candidateSource" && x.DataSourceRef == "candidateSources", candidateSection.Elements);

            var screeningField = response.Sections.Single(x => x.Id == "screening").Elements.Single();
            Assert.AreEqual("7", screeningField.QuestionMetadata?.QuestionOrder);
            Assert.AreEqual("QUESTION_MULTI_CHOICE", screeningField.QuestionMetadata?.QuestionType);
            Assert.AreEqual("Yes", screeningField.Options.Single().Value);
            Assert.AreEqual("1", screeningField.Options.Single().QuestionMetadata?.OptionKey);
        }

        [TestMethod]
        public async Task BuildAsync_MakesScreeningFieldIdsUniqueWhenSuccessFactorsReusesQuestionId()
        {
            var builder = new SuccessFactorsApplicationFormBuilder(
                Options.Create(new FeaturesConfig { CvParsing = true }),
                new FakeMetadataService(),
                CreateDictionaryFactory(),
                NullLogger<SuccessFactorsApplicationFormBuilder>.Instance);

            var response = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    JobId = "3140",
                    Reference = "REF-3140",
                    Title = "Driver",
                    LanguageCode = "en-GB",
                    RawQuestionnairePayload = JsonSerializer.Serialize(new SuccessFactorsApplicationSourcePayload
                    {
                        Job = new JobRequisition
                        {
                            JobReqId = "3140",
                            Country = "GB",
                            Deleted = "Not Deleted",
                            Status = "Open"
                        },
                        ScreeningQuestions =
                        [
                            new ScreeningQuestion
                            {
                                QuestionId = "-1",
                                Order = "1",
                                QuestionName = "Can you work weekends?",
                                QuestionType = "QUESTION_MULTI_CHOICE",
                                Required = true,
                                Choices = new SapListWrapper<ScreeningChoice>
                                {
                                    Results =
                                    [
                                        new ScreeningChoice { OptionId = "-1", OptionLabel = "Yes" },
                                        new ScreeningChoice { OptionId = "-1", OptionLabel = "No" }
                                    ]
                                }
                            },
                            new ScreeningQuestion
                            {
                                QuestionId = "-1",
                                Order = "2",
                                QuestionName = "Tell us about your experience.",
                                QuestionType = "QUESTION_TEXT",
                                Required = true
                            }
                        ]
                    }),
                    JobAttributes = new Dictionary<string, string?>
                    {
                        ["templateEntityName"] = "JobAppTemplate_242"
                    }
                },
                new ApplicationFormContentDto
                {
                    Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                },
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            var fields = response.Sections.Single(x => x.Id == "screening").Elements;

            Assert.AreEqual(2, fields.Select(x => x.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.AreEqual("question--1-1", fields[0].Id);
            Assert.AreEqual("question--1-1", fields[0].Name);
            Assert.AreEqual("question--1-1", fields[0].QuestionMetadata?.QuestionKey);
            Assert.AreEqual("question--1-1", fields[0].Options[0].QuestionMetadata?.QuestionKey);
            Assert.AreEqual("question--1-1-1", fields[0].Options[0].QuestionMetadata?.OptionKey);
            Assert.AreEqual("question--1-1-2", fields[0].Options[1].QuestionMetadata?.OptionKey);
            Assert.AreEqual("1", fields[0].QuestionMetadata?.QuestionOrder);
            Assert.AreEqual("question--1-2", fields[1].Id);
            Assert.AreEqual("question--1-2", fields[1].Name);
            Assert.AreEqual("question--1-2", fields[1].QuestionMetadata?.QuestionKey);
            Assert.AreEqual("2", fields[1].QuestionMetadata?.QuestionOrder);
        }

        [TestMethod]
        public async Task BuildAsync_IncludesSuccessPageContentFromGenericContent()
        {
            var builder = new SuccessFactorsApplicationFormBuilder(
                Options.Create(new FeaturesConfig { CvParsing = true }),
                new FakeMetadataService(),
                CreateDictionaryFactory(),
                NullLogger<SuccessFactorsApplicationFormBuilder>.Instance);

            var response = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    JobId = "3140",
                    Reference = "REF-3140",
                    Title = "Driver",
                    LanguageCode = "en-GB",
                    RawQuestionnairePayload = JsonSerializer.Serialize(new SuccessFactorsApplicationSourcePayload
                    {
                        Job = new JobRequisition
                        {
                            JobReqId = "3140",
                            Country = "GB",
                            Deleted = "Not Deleted",
                            Status = "Open"
                        }
                    }),
                    JobAttributes = new Dictionary<string, string?>
                    {
                        ["templateEntityName"] = "JobAppTemplate_242"
                    }
                },
                new ApplicationFormContentDto
                {
                    SuccessPageContent = new ApplicationSuccessPageDto
                    {
                        Id = Guid.Parse("d8e0932d-8d74-4d1c-a9af-71e4a7dc3c89"),
                        Name = "Completed",
                        ContentType = "applicationCompleted",
                        Route = new ApplicationSuccessPageRouteDto
                        {
                            Path = "/en/jobs/apply-successfactors/completed/"
                        },
                        Cultures = new Dictionary<string, ApplicationSuccessPageCultureDto>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["en-gb"] = new()
                            {
                                Path = "/en/jobs/apply-successfactors/completed/"
                            }
                        }
                    },
                    Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                },
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            Assert.IsNotNull(response.SuccessPageContent);
            Assert.AreEqual("Completed", response.SuccessPageContent.Name);
            Assert.AreEqual("/en/jobs/apply-successfactors/completed/", response.SuccessPageContent.Route?.Path);
            Assert.AreEqual("/en/jobs/apply-successfactors/completed/", response.SuccessPageContent.Cultures?["en-gb"].Path);
        }

        public TestContext TestContext { get; set; } = null!;

        [TestMethod]
        public async Task BuildAsync_AddsLenientPhoneValidationToGenericPhoneField()
        {
            var builder = new SuccessFactorsApplicationFormBuilder(
                Options.Create(new FeaturesConfig { CvParsing = true }),
                new FakeMetadataService(),
                CreateDictionaryFactory(),
                NullLogger<SuccessFactorsApplicationFormBuilder>.Instance);

            var response = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    JobId = "3140",
                    Reference = "REF-3140",
                    Title = "Driver",
                    LanguageCode = "en-GB",
                    RawQuestionnairePayload = JsonSerializer.Serialize(new SuccessFactorsApplicationSourcePayload
                    {
                        Job = new JobRequisition
                        {
                            JobReqId = "3140",
                            Country = "GB",
                            Deleted = "Not Deleted",
                            Status = "Open"
                        }
                    }),
                    JobAttributes = new Dictionary<string, string?>
                    {
                        ["templateEntityName"] = "JobAppTemplate_242"
                    }
                },
                new ApplicationFormContentDto
                {
                    Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                },
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            var phoneField = response.Sections.Single(x => x.Id == "candidate").Elements.Single(x => x.Id == "phoneNumber");

            Assert.AreEqual("tel", phoneField.ControlType);
            Assert.AreEqual(@"^[0-9+\s().-]{5,20}$", phoneField.Validation?.Pattern);
            Assert.AreEqual("Enter a valid phone number.", phoneField.Validation?.Message);
        }

        [TestMethod]
        public async Task BuildAsync_IncludesConfiguredExtrasWhenMetadataDoesNotAdvertiseThem()
        {
            var extras = new SuccessFactorsExtraFieldsConfig
            {
                Picklists =
                {
                    new SuccessFactorsExtraPicklistDefinition
                    {
                        DataSourceRef = "ethnicities",
                        PicklistId = "ETHNICGROUP_GBR"
                    }
                },
                Sections =
                {
                    new SuccessFactorsSectionDefinition
                    {
                        Section = SuccessFactorsSectionDefinition.JobApplicationDetails,
                        Fields =
                        {
                            new SuccessFactorsExtraFieldDefinition
                            {
                                FieldId = "ethnicity",
                                SapField = "ethnicity",
                                Stage = SuccessFactorsExtraFieldDefinition.StageJobApplication,
                                ControlType = "select",
                                DataSourceRef = "ethnicities",
                                Wrap = SuccessFactorsExtraFieldDefinition.WrapPicklist,
                                Required = true,
                                Label = "Ethnicity"
                            }
                        }
                    }
                }
            };

            var builder = new SuccessFactorsApplicationFormBuilder(
                Options.Create(new FeaturesConfig { CvParsing = true }),
                new FakeMetadataService(),
                CreateDictionaryFactory(),
                NullLogger<SuccessFactorsApplicationFormBuilder>.Instance,
                Options.Create(extras));

            var response = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    JobId = "3140",
                    Reference = "REF-3140",
                    Title = "Driver",
                    LanguageCode = "en-GB",
                    RawQuestionnairePayload = JsonSerializer.Serialize(new SuccessFactorsApplicationSourcePayload
                    {
                        Job = new JobRequisition
                        {
                            JobReqId = "3140",
                            Country = "GB",
                            Deleted = "Not Deleted",
                            Status = "Open"
                        }
                    }),
                    JobAttributes = new Dictionary<string, string?>
                    {
                        ["templateEntityName"] = "JobAppTemplate_242"
                    }
                },
                new ApplicationFormContentDto
                {
                    Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                },
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            var jobApplicationSection = response.Sections.Single(x => x.Id == "jobApplicationDetails");
            var ethnicity = jobApplicationSection.Elements.Single(x => x.Id == "ethnicity");

            Assert.IsTrue(ethnicity.Required);
            Assert.AreEqual("ethnicities", ethnicity.DataSourceRef);
            Assert.IsTrue(response.DataSources.ContainsKey("ethnicities"));
        }

        [TestMethod]
        public async Task BuildAsync_MarksSapRequiredCandidateFieldsAsRequiredWhenTemplateDoesNotRequireThem()
        {
            var builder = new SuccessFactorsApplicationFormBuilder(
                Options.Create(new FeaturesConfig { CvParsing = true }),
                new FakeMetadataService(
                    CreateField("cellPhone", templateRequired: false, applicationRequired: true, label: "Primary Phone"),
                    CreateField("address", templateRequired: false, applicationRequired: true, label: "Home Address"),
                    CreateField("city", templateRequired: false, applicationRequired: true, label: "City"),
                    CreateField("zip", templateRequired: false, applicationRequired: true, label: "Postcode")),
                CreateDictionaryFactory(),
                NullLogger<SuccessFactorsApplicationFormBuilder>.Instance);

            var response = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    JobId = "7453",
                    Reference = "50142613",
                    Title = "Engineering Apprentice",
                    LanguageCode = "en-GB",
                    RawQuestionnairePayload = JsonSerializer.Serialize(new SuccessFactorsApplicationSourcePayload
                    {
                        Job = new JobRequisition
                        {
                            JobReqId = "7453",
                            Country = "GB",
                            Deleted = "Not Deleted",
                            Status = "Open"
                        }
                    }),
                    JobAttributes = new Dictionary<string, string?>
                    {
                        ["templateEntityName"] = "JobAppTemplate_242"
                    }
                },
                new ApplicationFormContentDto
                {
                    Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                },
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            var candidateFields = response.Sections.Single(x => x.Id == "candidate").Elements;

            AssertRequired(candidateFields, "phoneNumber");
            AssertRequired(candidateFields, "addressLine1");
            AssertRequired(candidateFields, "city");
            AssertRequired(candidateFields, "postCode");
        }

        [TestMethod]
        public async Task BuildAsync_MarksSapRequiredFieldsViaCoreFallbackWhenTemplateDoesNotResolve()
        {
            // Mirrors the live defect: the requisition's appTemplateId builds a templateEntityName
            // that does not match any real JobAppTemplate_* entity, so GetMergedApplyFields returns
            // nothing and the builder falls back to the core field set. The core path must still
            // surface SAP-required fields rather than emitting them as optional.
            var builder = new SuccessFactorsApplicationFormBuilder(
                Options.Create(new FeaturesConfig { CvParsing = true }),
                FakeMetadataService.WithCoreOnly(
                    CreateCoreField("cellPhone", alwaysRequired: true, label: "Primary Phone"),
                    CreateCoreField("address", alwaysRequired: true, label: "Home Address"),
                    CreateCoreField("city", alwaysRequired: true, label: "City"),
                    CreateCoreField("zip", alwaysRequired: true, label: "Postcode")),
                CreateDictionaryFactory(),
                NullLogger<SuccessFactorsApplicationFormBuilder>.Instance);

            var response = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    JobId = "7453",
                    Reference = "50142613",
                    Title = "Engineering Apprentice",
                    LanguageCode = "en-GB",
                    RawQuestionnairePayload = JsonSerializer.Serialize(new SuccessFactorsApplicationSourcePayload
                    {
                        Job = new JobRequisition
                        {
                            JobReqId = "7453",
                            Country = "GB",
                            Deleted = "Not Deleted",
                            Status = "Open"
                        }
                    }),
                    JobAttributes = new Dictionary<string, string?>
                    {
                        ["templateEntityName"] = "JobAppTemplate_242"
                    }
                },
                new ApplicationFormContentDto
                {
                    Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                },
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            var candidateFields = response.Sections.Single(x => x.Id == "candidate").Elements;

            AssertRequired(candidateFields, "phoneNumber");
            AssertRequired(candidateFields, "addressLine1");
            AssertRequired(candidateFields, "city");
            AssertRequired(candidateFields, "postCode");
        }

        [TestMethod]
        public async Task BuildAsync_SkipsFieldsSapMarksHiddenViaLabelPrefix()
        {
            // SAP cannot set `viewable` to false on standard fields it wants hidden, so it flags
            // them by prefixing the label with "Hidden -" (e.g. "Hidden - standard state field").
            // The builder must not surface such fields even though they remain creatable.
            var builder = new SuccessFactorsApplicationFormBuilder(
                Options.Create(new FeaturesConfig { CvParsing = true }),
                new FakeMetadataService(
                    CreateField("state", templateRequired: false, label: "Hidden - standard state field")),
                CreateDictionaryFactory(),
                NullLogger<SuccessFactorsApplicationFormBuilder>.Instance);

            var response = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    JobId = "7453",
                    Reference = "50142613",
                    Title = "Engineering Apprentice",
                    LanguageCode = "en-GB",
                    RawQuestionnairePayload = JsonSerializer.Serialize(new SuccessFactorsApplicationSourcePayload
                    {
                        Job = new JobRequisition
                        {
                            JobReqId = "7453",
                            Country = "GB",
                            Deleted = "Not Deleted",
                            Status = "Open"
                        }
                    }),
                    JobAttributes = new Dictionary<string, string?>
                    {
                        ["templateEntityName"] = "JobAppTemplate_242"
                    }
                },
                new ApplicationFormContentDto
                {
                    Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                },
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            var candidateFields = response.Sections.Single(x => x.Id == "candidate").Elements;

            Assert.IsFalse(candidateFields.Any(x => x.Id == "regionCode"), "Hidden state field should not render.");
        }

        [TestMethod]
        public async Task BuildAsync_IncludesConfiguredStaticDataSources()
        {
            var extras = new SuccessFactorsExtraFieldsConfig
            {
                StaticDataSources =
                {
                    new SuccessFactorsExtraStaticDataSourceDefinition
                    {
                        DataSourceRef = "fullPartTimePreferences",
                        Options =
                        {
                            new SuccessFactorsExtraStaticOptionDefinition { Value = "1", Label = "Full Time" },
                            new SuccessFactorsExtraStaticOptionDefinition { Value = "2", Label = "Part Time" }
                        }
                    }
                },
                Sections =
                {
                    new SuccessFactorsSectionDefinition
                    {
                        Section = SuccessFactorsSectionDefinition.Candidate,
                        Fields =
                        {
                            new SuccessFactorsExtraFieldDefinition
                            {
                                FieldId = "fullPartTimePreference",
                                SapField = "fullPartTimePreference",
                                Stage = SuccessFactorsExtraFieldDefinition.StageCandidate,
                                ControlType = "select",
                                DataSourceRef = "fullPartTimePreferences",
                                Wrap = SuccessFactorsExtraFieldDefinition.WrapRaw,
                                Required = true,
                                Label = "Are you looking for full time / part time employment?"
                            }
                        }
                    }
                }
            };

            var builder = new SuccessFactorsApplicationFormBuilder(
                Options.Create(new FeaturesConfig { CvParsing = true }),
                new FakeMetadataService(),
                CreateDictionaryFactory(),
                NullLogger<SuccessFactorsApplicationFormBuilder>.Instance,
                Options.Create(extras));

            var response = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    JobId = "3140",
                    Reference = "REF-3140",
                    Title = "Driver",
                    LanguageCode = "en-GB",
                    RawQuestionnairePayload = JsonSerializer.Serialize(new SuccessFactorsApplicationSourcePayload
                    {
                        Job = new JobRequisition
                        {
                            JobReqId = "3140",
                            Country = "GB",
                            Deleted = "Not Deleted",
                            Status = "Open"
                        }
                    }),
                    JobAttributes = new Dictionary<string, string?>
                    {
                        ["templateEntityName"] = "JobAppTemplate_242"
                    }
                },
                new ApplicationFormContentDto
                {
                    Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                },
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            var field = response.Sections.Single(x => x.Id == "candidate").Elements.Single(x => x.Id == "fullPartTimePreference");
            var dataSource = response.DataSources["fullPartTimePreferences"];

            Assert.AreEqual("select", field.ControlType);
            Assert.AreEqual("fullPartTimePreferences", field.DataSourceRef);
            Assert.AreEqual("static", dataSource.SourceMode);
            Assert.AreEqual("1", dataSource.Options[0].Value);
            Assert.AreEqual("Full Time", dataSource.Options[0].Label);
            Assert.AreEqual("2", dataSource.Options[1].Value);
            Assert.AreEqual("Part Time", dataSource.Options[1].Label);
        }

        [TestMethod]
        public async Task BuildAsync_OrdersExtraCandidateFieldsByConfiguredOrderAmongCoreFields()
        {
            // address2 (Order 650) must render between the core addressLine1 (600) and city (700);
            // an extra without an explicit Order keeps the legacy position after all core fields.
            var extras = new SuccessFactorsExtraFieldsConfig
            {
                Sections =
                {
                    new SuccessFactorsSectionDefinition
                    {
                        Section = SuccessFactorsSectionDefinition.Candidate,
                        Fields =
                        {
                            new SuccessFactorsExtraFieldDefinition
                            {
                                FieldId = "address2",
                                SapField = "address2",
                                Stage = SuccessFactorsExtraFieldDefinition.StageCandidate,
                                ControlType = "text",
                                Wrap = SuccessFactorsExtraFieldDefinition.WrapRaw,
                                Required = true,
                                Label = "Address 2",
                                Order = 650
                            },
                            new SuccessFactorsExtraFieldDefinition
                            {
                                FieldId = "noOrderExtra",
                                SapField = "noOrderExtra",
                                Stage = SuccessFactorsExtraFieldDefinition.StageCandidate,
                                ControlType = "text",
                                Wrap = SuccessFactorsExtraFieldDefinition.WrapRaw,
                                Label = "No Order Extra"
                            }
                        }
                    }
                }
            };

            var builder = new SuccessFactorsApplicationFormBuilder(
                Options.Create(new FeaturesConfig { CvParsing = true }),
                new FakeMetadataService(
                    CreateField("address", templateRequired: false, label: "Home Address"),
                    CreateField("city", templateRequired: false, label: "City")),
                CreateDictionaryFactory(),
                NullLogger<SuccessFactorsApplicationFormBuilder>.Instance,
                Options.Create(extras));

            var response = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    JobId = "3140",
                    Reference = "REF-3140",
                    Title = "Driver",
                    LanguageCode = "en-GB",
                    RawQuestionnairePayload = JsonSerializer.Serialize(new SuccessFactorsApplicationSourcePayload
                    {
                        Job = new JobRequisition
                        {
                            JobReqId = "3140",
                            Country = "GB",
                            Deleted = "Not Deleted",
                            Status = "Open"
                        }
                    }),
                    JobAttributes = new Dictionary<string, string?>
                    {
                        ["templateEntityName"] = "JobAppTemplate_242"
                    }
                },
                new ApplicationFormContentDto
                {
                    Sections = new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                },
                new ApplicationFormRenderOptions(),
                TestContext.CancellationToken);

            var ids = response.Sections.Single(x => x.Id == "candidate").Elements.Select(x => x.Id).ToList();

            var addressLine1Index = ids.IndexOf("addressLine1");
            var address2Index = ids.IndexOf("address2");
            var cityIndex = ids.IndexOf("city");

            Assert.IsTrue(addressLine1Index >= 0 && address2Index >= 0 && cityIndex >= 0);
            Assert.IsTrue(addressLine1Index < address2Index, "address2 should follow addressLine1");
            Assert.IsTrue(address2Index < cityIndex, "address2 should precede city");

            // SAP rejects the submission without address2, so it stays required.
            var address2 = response.Sections.Single(x => x.Id == "candidate").Elements.Single(x => x.Id == "address2");
            Assert.IsTrue(address2.Required);

            // The extra without an explicit Order keeps the legacy position after every core field.
            Assert.AreEqual("noOrderExtra", ids[^1]);
        }

        private static ICultureDictionaryFactory CreateDictionaryFactory()
        {
            var dictionaryFactory = new Mock<ICultureDictionaryFactory>(MockBehavior.Strict);
            var dictionary = new Mock<ICultureDictionary>(MockBehavior.Strict);

            dictionary
                .Setup(x => x[It.IsAny<string>()])
                .Returns((string key) => key);

            dictionaryFactory
                .Setup(x => x.CreateDictionary())
                .Returns(dictionary.Object);

            return dictionaryFactory.Object;
        }

        private static void AssertRequired(IReadOnlyList<ApplicationFieldDto> fields, string fieldId)
        {
            var field = fields.Single(x => x.Id == fieldId);

            Assert.IsTrue(field.Required, fieldId);
            Assert.IsTrue(field.Validation?.Required, fieldId);
        }

        private sealed class FakeMetadataService : ISuccessFactorsMetadataService
        {
            private readonly List<CombinedApplyField> overrides;
            private readonly List<CoreApplyField> coreFields;
            private readonly bool mergedResolves;

            public FakeMetadataService(params CombinedApplyField[] overrides)
            {
                this.overrides = overrides.ToList();
                coreFields = new List<CoreApplyField>();
                mergedResolves = true;
            }

            private FakeMetadataService(List<CoreApplyField> coreFields)
            {
                overrides = new List<CombinedApplyField>();
                this.coreFields = coreFields;
                mergedResolves = false;
            }

            /// <summary>
            /// Simulates the live case where the template name does not resolve, so the merged
            /// lookup returns nothing and only the core field set is available.
            /// </summary>
            public static FakeMetadataService WithCoreOnly(params CoreApplyField[] coreFields) =>
                new(coreFields.ToList());

            public Task<List<CoreApplyField>> GetCoreApplyFields(CancellationToken cancellationToken = default) =>
                Task.FromResult(new List<CoreApplyField>(coreFields));

            public Task<List<CombinedApplyField>> GetMergedApplyFields(string templateEntityName, CancellationToken cancellationToken = default) =>
                mergedResolves
                    ? Task.FromResult(new List<CombinedApplyField>
                    {
                        CreateField("salutation", templateRequired: false),
                        CreateField("cellPhone", templateRequired: false),
                        CreateField("address", templateRequired: false),
                        CreateField("city", templateRequired: false),
                        CreateField("state", templateRequired: false),
                        CreateField("zip", templateRequired: false),
                        CreateField("candidateSource", templateRequired: false)
                    }
                    .Concat(overrides)
                    .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(x => x.Last())
                    .ToList())
                    : Task.FromResult(new List<CombinedApplyField>());
        }

        private static CoreApplyField CreateCoreField(string name, bool alwaysRequired, string? label = null)
        {
            return new CoreApplyField(
                Name: name,
                Label: label ?? name,
                Type: "string",
                ExistsInAllTemplates: true,
                TemplateCount: 1,
                RequiredCount: alwaysRequired ? 1 : 0,
                CreatableCount: 1,
                CanCreateCount: alwaysRequired ? 1 : 0,
                AlwaysRequired: alwaysRequired,
                EverRequired: alwaysRequired,
                AlwaysCreatable: true,
                EverCreatable: true,
                AlwaysCanCreate: alwaysRequired,
                EverCanCreate: alwaysRequired,
                IsPicklist: false,
                PicklistId: null,
                Sensitive: false,
                ApplicationInsertable: true,
                ApplicationUpdatable: true,
                ApplicationUpsertable: false,
                ApplicationViewable: true);
        }

        private static CombinedApplyField CreateField(string name, bool templateRequired, bool? applicationRequired = null, string? label = null)
        {
            return new CombinedApplyField(
                Name: name,
                Label: label ?? name,
                Type: "string",
                TemplateRequired: templateRequired,
                TemplateViewable: true,
                ApplicationRequired: applicationRequired ?? templateRequired,
                ApplicationInsertable: true,
                ApplicationUpdatable: true,
                ApplicationUpsertable: false,
                ApplicationViewable: true,
                IsPicklist: false,
                PicklistId: null,
                Sensitive: false,
                FieldControl: null,
                TemplateKind: SapTemplateFieldKind.NonNavigation,
                ExistsInTemplate: true,
                ExistsInApplication: true);
        }
    }
}
