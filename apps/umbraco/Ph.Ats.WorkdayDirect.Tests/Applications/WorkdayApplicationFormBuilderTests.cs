using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.EasyApply;
using Ph.Ats.WorkdayDirect.Rest;
using Ph.Ats.WorkdayDirect.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Umbraco.Cms.Core.Dictionary;

namespace Ph.Ats.WorkdayDirect.Tests.Applications
{
    [TestClass]
    public sealed class WorkdayApplicationFormBuilderTests
    {
        private static void SetupApplicantSources(Mock<IWorkdayLookupService> lookupService)
        {
            lookupService
                .Setup(x => x.GetApplicantSourcesAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
        }

        private static void SetupPhoneTypes(Mock<IWorkdayLookupService> lookupService, params KeyValuePair<string, string>[] phoneTypes)
        {
            lookupService
                .Setup(x => x.GetPhoneTypesAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(phoneTypes.ToList());
        }

        private static WorkdayApplicationFormBuilder CreateBuilder(
            Mock<IWorkdayLookupService> lookupService,
            Mock<IPersonalDataSettingsProvider> personalDataSettingsProvider,
            Mock<ICultureDictionaryFactory> dictionaryFactory,
            WorkdayApply? apply = null)
        {
            return new WorkdayApplicationFormBuilder(
                lookupService.Object,
                Mock.Of<IWorkdayRestClient>(),
                Options.Create(new FeaturesConfig
                {
                    CvParsing = true,
                    CrmCandidateCreation = true
                }),
                Options.Create(new WorkdayConfig
                {
                    DefaultLanguageCode = "en",
                    Auth = new WorkdayAuth { ClientId = "id", ClientSecret = "secret" },
                    RefreshTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["en"] = "token" },
                    Endpoints = new WorkdayEndpoints
                    {
                        ServiceBase = new Uri("https://example.workday.com/ccx/"),
                        Tenant = "tenant",
                        Soap = new SoapConfig(),
                        Rest = new RestConfig(),
                        Raas = new RaaSConfig()
                    },
                    Mapping = new WorkdayMapping(),
                    Apply = apply ?? new WorkdayApply(),
                    XmlTemplatesRootPath = "App_Plugins/Workday",
                    JobPostingSiteId = "External"
                }),
                personalDataSettingsProvider.Object,
                dictionaryFactory.Object,
                NullLogger<WorkdayApplicationFormBuilder>.Instance);
        }

        [TestMethod]
        public async Task BuildAsync_IncludesSuccessPageContentFromGenericContent()
        {
            var lookupService = new Mock<IWorkdayLookupService>(MockBehavior.Strict);
            var personalDataSettingsProvider = new Mock<IPersonalDataSettingsProvider>(MockBehavior.Strict);
            var dictionaryFactory = new Mock<ICultureDictionaryFactory>(MockBehavior.Strict);
            var dictionary = new Mock<ICultureDictionary>(MockBehavior.Strict);

            SetupApplicantSources(lookupService);
            SetupPhoneTypes(lookupService, new("phone-mobile", "Mobile"), new("phone-landline", "Landline"));

            personalDataSettingsProvider
                .Setup(x => x.GetSettingsForCountry("GBR"))
                .Returns(new PersonalDataCollectionSettings());

            dictionary
                .Setup(x => x[It.IsAny<string>()])
                .Returns((string key) => key);

            dictionaryFactory
                .Setup(x => x.CreateDictionary())
                .Returns(dictionary.Object);

            var builder = CreateBuilder(lookupService, personalDataSettingsProvider, dictionaryFactory);

            var content = new ApplicationFormContentDto
            {
                SuccessPageContent = new ApplicationSuccessPageDto
                {
                    Id = Guid.Parse("7a6a86b7-61b8-476e-bc3b-76bd9cdee8bd"),
                    Name = "Completed",
                    ContentType = "applicationCompleted",
                    Route = new ApplicationSuccessPageRouteDto
                    {
                        Path = "/en/jobs/apply-workday/completed/"
                    },
                    Cultures = new Dictionary<string, ApplicationSuccessPageCultureDto>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["en-us"] = new()
                        {
                            Path = "/en/jobs/apply-workday/completed/"
                        }
                    }
                }
            };

            var result = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    LanguageCode = "en-US",
                    JobId = "r0019205",
                    OriginalId = "r0019205",
                    Reference = "r0019205",
                    Title = "Engineer",
                    Locations =
                    [
                        new ApplicationFormSourceLocationData
                        {
                            CountryCode = "GBR"
                        }
                    ]
                },
                content,
                new ApplicationFormRenderOptions
                {
                    SchemaVersion = "1.0.0",
                    FormType = "jobApplication"
                },
                CancellationToken.None);

            Assert.IsNotNull(result.SuccessPageContent);
            Assert.AreEqual("Completed", result.SuccessPageContent.Name);
            Assert.AreEqual("/en/jobs/apply-workday/completed/", result.SuccessPageContent.Route?.Path);
            Assert.AreEqual("/en/jobs/apply-workday/completed/", result.SuccessPageContent.Cultures?["en-us"].Path);
        }

        [TestMethod]
        public async Task BuildAsync_AddsLenientPhoneValidationToGenericPhoneField()
        {
            var lookupService = new Mock<IWorkdayLookupService>(MockBehavior.Strict);
            var personalDataSettingsProvider = new Mock<IPersonalDataSettingsProvider>(MockBehavior.Strict);
            var dictionaryFactory = new Mock<ICultureDictionaryFactory>(MockBehavior.Strict);
            var dictionary = new Mock<ICultureDictionary>(MockBehavior.Strict);

            SetupApplicantSources(lookupService);
            SetupPhoneTypes(lookupService, new("phone-mobile", "Mobile"), new("phone-landline", "Landline"));

            personalDataSettingsProvider
                .Setup(x => x.GetSettingsForCountry("GBR"))
                .Returns(new PersonalDataCollectionSettings());

            dictionary
                .Setup(x => x[It.IsAny<string>()])
                .Returns((string key) => key);

            dictionaryFactory
                .Setup(x => x.CreateDictionary())
                .Returns(dictionary.Object);

            var builder = CreateBuilder(lookupService, personalDataSettingsProvider, dictionaryFactory);

            var result = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    LanguageCode = "en-US",
                    JobId = "r0019205",
                    OriginalId = "r0019205",
                    Reference = "r0019205",
                    Title = "Engineer",
                    Locations =
                    [
                        new ApplicationFormSourceLocationData
                        {
                            CountryCode = "GBR"
                        }
                    ]
                },
                new ApplicationFormContentDto(),
                new ApplicationFormRenderOptions
                {
                    SchemaVersion = "1.0.0",
                    FormType = "jobApplication"
                },
                CancellationToken.None);

            var phoneField = result.Sections.Single(section => section.Id == "candidate").Elements.Single(field => field.Id == "phoneNumber");

            Assert.AreEqual(@"^[0-9+\s().-]{5,20}$", phoneField.Validation?.Pattern);
            Assert.AreEqual("Enter a valid phone number.", phoneField.Validation?.Message);
        }

        [TestMethod]
        public async Task BuildAsync_PreSelectsPhoneTypeMatchingConfiguredLabel()
        {
            var lookupService = new Mock<IWorkdayLookupService>(MockBehavior.Strict);
            var personalDataSettingsProvider = new Mock<IPersonalDataSettingsProvider>(MockBehavior.Strict);
            var dictionaryFactory = new Mock<ICultureDictionaryFactory>(MockBehavior.Strict);
            var dictionary = new Mock<ICultureDictionary>(MockBehavior.Strict);

            SetupApplicantSources(lookupService);
            SetupPhoneTypes(lookupService, new("phone-landline", "Landline"), new("phone-mobile", "Mobile"));

            personalDataSettingsProvider
                .Setup(x => x.GetSettingsForCountry("GBR"))
                .Returns(new PersonalDataCollectionSettings());

            dictionary
                .Setup(x => x[It.IsAny<string>()])
                .Returns((string key) => key);

            dictionaryFactory
                .Setup(x => x.CreateDictionary())
                .Returns(dictionary.Object);

            var builder = CreateBuilder(lookupService, personalDataSettingsProvider, dictionaryFactory);

            var result = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    LanguageCode = "en-US",
                    JobId = "r0019205",
                    OriginalId = "r0019205",
                    Reference = "r0019205",
                    Title = "Engineer",
                    Locations = [new ApplicationFormSourceLocationData { CountryCode = "GBR" }]
                },
                new ApplicationFormContentDto(),
                new ApplicationFormRenderOptions { SchemaVersion = "1.0.0", FormType = "jobApplication" },
                CancellationToken.None);

            var phoneTypeField = result.Sections.Single(section => section.Id == "candidate").Elements.Single(field => field.Id == "phoneType");

            Assert.AreEqual("phone-mobile", phoneTypeField.DefaultValue);
        }

        [TestMethod]
        public async Task BuildAsync_DoesNotPreSelectPhoneTypeWhenNoLabelMatches()
        {
            var lookupService = new Mock<IWorkdayLookupService>(MockBehavior.Strict);
            var personalDataSettingsProvider = new Mock<IPersonalDataSettingsProvider>(MockBehavior.Strict);
            var dictionaryFactory = new Mock<ICultureDictionaryFactory>(MockBehavior.Strict);
            var dictionary = new Mock<ICultureDictionary>(MockBehavior.Strict);

            SetupApplicantSources(lookupService);
            SetupPhoneTypes(lookupService, new("phone-landline", "Landline"), new("phone-fax", "Fax"));

            personalDataSettingsProvider
                .Setup(x => x.GetSettingsForCountry("GBR"))
                .Returns(new PersonalDataCollectionSettings());

            dictionary
                .Setup(x => x[It.IsAny<string>()])
                .Returns((string key) => key);

            dictionaryFactory
                .Setup(x => x.CreateDictionary())
                .Returns(dictionary.Object);

            var builder = CreateBuilder(lookupService, personalDataSettingsProvider, dictionaryFactory);

            var result = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    LanguageCode = "en-US",
                    JobId = "r0019205",
                    OriginalId = "r0019205",
                    Reference = "r0019205",
                    Title = "Engineer",
                    Locations = [new ApplicationFormSourceLocationData { CountryCode = "GBR" }]
                },
                new ApplicationFormContentDto(),
                new ApplicationFormRenderOptions { SchemaVersion = "1.0.0", FormType = "jobApplication" },
                CancellationToken.None);

            var phoneTypeField = result.Sections.Single(section => section.Id == "candidate").Elements.Single(field => field.Id == "phoneType");

            Assert.IsNull(phoneTypeField.DefaultValue);
        }

        [TestMethod]
        public async Task BuildAsync_OrdersQuestionnaireQuestionsByWorkdayAlphabeticOrder()
        {
            var lookupService = new Mock<IWorkdayLookupService>(MockBehavior.Strict);
            var personalDataSettingsProvider = new Mock<IPersonalDataSettingsProvider>(MockBehavior.Strict);
            var dictionaryFactory = new Mock<ICultureDictionaryFactory>(MockBehavior.Strict);
            var dictionary = new Mock<ICultureDictionary>(MockBehavior.Strict);

            SetupApplicantSources(lookupService);
            SetupPhoneTypes(lookupService, new KeyValuePair<string, string>("phone-mobile", "Mobile"));

            personalDataSettingsProvider
                .Setup(x => x.GetSettingsForCountry("GBR"))
                .Returns(new PersonalDataCollectionSettings());

            dictionary
                .Setup(x => x[It.IsAny<string>()])
                .Returns((string key) => key);

            dictionaryFactory
                .Setup(x => x.CreateDictionary())
                .Returns(dictionary.Object);

            var builder = CreateBuilder(lookupService, personalDataSettingsProvider, dictionaryFactory);

            // Questions arrive out of order (Q_Order j, a, c) exactly as in the real Workday RaaS report.
            var questionnairePayload =
                """
                [
                  {
                    "questionnaireId": "set-1",
                    "reference": "Set 1",
                    "name": "Set 1",
                    "questions": [
                      { "id": "q-relocate", "type": "MULTIPLE_CHOICE_SINGLE_SELECT", "name": "Relocate", "order": "j", "required": true },
                      { "id": "q-eligibility", "type": "MULTIPLE_CHOICE_SINGLE_SELECT", "name": "Work Eligibility", "order": "a", "required": true },
                      { "id": "q-previous", "type": "MULTIPLE_CHOICE_SINGLE_SELECT", "name": "Previous Employee", "order": "c", "required": true }
                    ]
                  }
                ]
                """;

            var result = await builder.BuildAsync(
                new ApplicationFormSourceData
                {
                    LanguageCode = "en-US",
                    JobId = "r0019205",
                    OriginalId = "r0019205",
                    Reference = "r0019205",
                    Title = "Engineer",
                    Locations = [new ApplicationFormSourceLocationData { CountryCode = "GBR" }],
                    RawQuestionnairePayload = questionnairePayload
                },
                new ApplicationFormContentDto(),
                new ApplicationFormRenderOptions { SchemaVersion = "1.0.0", FormType = "jobApplication" },
                CancellationToken.None);

            var questionnaireSection = result.Sections.Single(section => section.Id == "questionnaire-set-1");
            var renderedOrder = questionnaireSection.Elements.Select(field => field.Id).ToArray();

            CollectionAssert.AreEqual(
                new[] { "question-q-eligibility", "question-q-previous", "question-q-relocate" },
                renderedOrder);

            // DisplayOrder metadata should reflect the rendered position, not the raw alphabetic token.
            Assert.AreEqual(0, questionnaireSection.Elements[0].QuestionMetadata?.DisplayOrder);
            Assert.AreEqual(1, questionnaireSection.Elements[1].QuestionMetadata?.DisplayOrder);
            Assert.AreEqual(2, questionnaireSection.Elements[2].QuestionMetadata?.DisplayOrder);

            // The raw Workday order token is preserved for the submission payload.
            Assert.AreEqual("a", questionnaireSection.Elements[0].QuestionMetadata?.QuestionOrder);
        }
    }
}
