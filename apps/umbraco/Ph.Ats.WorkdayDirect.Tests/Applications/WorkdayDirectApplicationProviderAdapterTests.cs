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
    public sealed class WorkdayDirectApplicationProviderAdapterTests
    {
        [TestMethod]
        public async Task GenerateRawPayloadAsync_ReturnsSerializedSoapXml()
        {
            var lookupService = new Mock<IWorkdayLookupService>(MockBehavior.Strict);
            var applicationService = new Mock<IWorkdayApplicationService>(MockBehavior.Strict);
            var restClient = new Mock<IWorkdayRestClient>(MockBehavior.Strict);
            var personalDataSettingsProvider = new Mock<IPersonalDataSettingsProvider>(MockBehavior.Strict);
            var dictionaryFactory = new Mock<ICultureDictionaryFactory>(MockBehavior.Strict);
            var dictionary = new Mock<ICultureDictionary>(MockBehavior.Strict);

            personalDataSettingsProvider
                .Setup(x => x.GetSettingsForCountry(It.IsAny<string>()))
                .Returns(new PersonalDataCollectionSettings());

            dictionary
                .Setup(x => x[It.IsAny<string>()])
                .Returns((string key) => key);

            dictionaryFactory
                .Setup(x => x.CreateDictionary())
                .Returns(dictionary.Object);

            var formBuilder = new WorkdayApplicationFormBuilder(
                lookupService.Object,
                restClient.Object,
                Options.Create(new FeaturesConfig()),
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
                    Apply = new WorkdayApply(),
                    XmlTemplatesRootPath = "App_Plugins/Workday",
                    JobPostingSiteId = "External"
                }),
                personalDataSettingsProvider.Object,
                dictionaryFactory.Object,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<WorkdayApplicationFormBuilder>.Instance);
            var submissionMapper = new WorkdayApplicationSubmissionMapper();

            var request = new ApplicationSubmitRequest
            {
                FormId = "workday-123",
                JobId = "123",
                Values =
                [
                    new ApplicationSubmissionValueDto { FieldId = "firstName", Name = "firstName", Value = "Test" },
                    new ApplicationSubmissionValueDto { FieldId = "lastName", Name = "lastName", Value = "Candidate" },
                    new ApplicationSubmissionValueDto { FieldId = "emailAddress", Name = "emailAddress", Value = "candidate@workday-test.invalid" }
                ]
            };

            applicationService
                .Setup(x => x.GenerateCandidateRequestXmlAsync(
                    It.IsAny<Ph.Ats.WorkdayDirect.Models.CandidateApplicationData>(),
                    "en-US",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync("<env:Envelope />");

            var adapter = new WorkdayDirectApplicationProviderAdapter(
                lookupService.Object,
                applicationService.Object,
                restClient.Object,
                Options.Create(new WorkdayConfig
                {
                    DefaultLanguageCode = "en",
                    XmlTemplatesRootPath = "soap",
                    JobPostingSiteId = "site",
                    Auth = new WorkdayAuth
                    {
                        ClientId = "client",
                        ClientSecret = "secret"
                    },
                    RefreshTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["en-US"] = "token"
                    },
                    Endpoints = new WorkdayEndpoints
                    {
                        ServiceBase = new Uri("https://example.com/ccx/"),
                        Tenant = "tenant",
                        Soap = new SoapConfig(),
                        Rest = new RestConfig(),
                        Raas = new RaaSConfig()
                    },
                    Mapping = new WorkdayMapping(),
                    Apply = new WorkdayApply()
                }),
                formBuilder,
                submissionMapper);

            var result = await adapter.GenerateRawPayloadAsync(request, "en-US", CancellationToken.None);

            Assert.AreEqual("<env:Envelope />", result.RawPayload);
            Assert.AreEqual("application/xml", result.ContentType);
            Assert.AreEqual("xml", result.Format);
        }
    }
}
