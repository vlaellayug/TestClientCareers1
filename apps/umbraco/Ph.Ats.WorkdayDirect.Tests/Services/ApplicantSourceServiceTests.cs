using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Services;

namespace Ph.Ats.WorkdayDirect.Tests.Services
{
    [TestClass]
    public sealed class ApplicantSourceServiceTests
    {
        [TestMethod]
        public async Task GetApplicantSourceOrDefault_ResolvesWhenIncomingValueIsSourceKey()
        {
            // The candidate-facing "How did you hear about us?" dropdown submits the Workday source key (WID)
            // as the option value, not the label. The service must resolve it to that same key.
            const string googleWid = "78e2df1130ed1001673d7e81857b0001";

            var lookupService = new Mock<IWorkdayLookupService>(MockBehavior.Strict);
            lookupService
                .Setup(x => x.GetApplicantSourcesAsync("en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    new KeyValuePair<string, string>(googleWid, "Google"),
                    new KeyValuePair<string, string>("514bb18f9ff501a8a59c679da54e540d", "LinkedIn")
                ]);

            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetApplicantSourceAsync("en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync((Ph.Ats.WorkdayDirect.Models.WorkdayReference?)null);

            var service = CreateService(lookupService, integrationsService, new WorkdaySourceMapping { Mode = MatchingMode.Auto });

            var result = await service.GetApplicantSourceOrDefault(googleWid, "en-US", TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.AreEqual(googleWid, result.ID.Value);
        }

        [TestMethod]
        public async Task GetApplicantSourceOrDefault_ResolvesWhenIncomingValueIsSourceLabel()
        {
            // Referral-link source strings still arrive as labels; that path must keep working.
            const string linkedInWid = "514bb18f9ff501a8a59c679da54e540d";

            var lookupService = new Mock<IWorkdayLookupService>(MockBehavior.Strict);
            lookupService
                .Setup(x => x.GetApplicantSourcesAsync("en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    new KeyValuePair<string, string>("78e2df1130ed1001673d7e81857b0001", "Google"),
                    new KeyValuePair<string, string>(linkedInWid, "LinkedIn")
                ]);

            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetApplicantSourceAsync("en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync((Ph.Ats.WorkdayDirect.Models.WorkdayReference?)null);

            var service = CreateService(lookupService, integrationsService, new WorkdaySourceMapping { Mode = MatchingMode.Auto });

            var result = await service.GetApplicantSourceOrDefault("LinkedIn", "en-US", TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.AreEqual(linkedInWid, result.ID.Value);
        }

        [TestMethod]
        public async Task GetApplicantSourceOrDefault_ReturnsNullWhenNoMatchAndNoDefault()
        {
            var lookupService = new Mock<IWorkdayLookupService>(MockBehavior.Strict);
            lookupService
                .Setup(x => x.GetApplicantSourcesAsync("en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    new KeyValuePair<string, string>("78e2df1130ed1001673d7e81857b0001", "Google")
                ]);

            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetApplicantSourceAsync("en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync((Ph.Ats.WorkdayDirect.Models.WorkdayReference?)null);

            var service = CreateService(lookupService, integrationsService, new WorkdaySourceMapping { Mode = MatchingMode.Auto });

            var result = await service.GetApplicantSourceOrDefault("does-not-exist", "en-US", TestContext.CancellationToken);

            Assert.IsNull(result);
        }

        private static ApplicantSourceService CreateService(
            Mock<IWorkdayLookupService> lookupService,
            Mock<IWorkdayIntegrationsService> integrationsService,
            WorkdaySourceMapping sourceMapping)
        {
            return new ApplicantSourceService(
                lookupService.Object,
                integrationsService.Object,
                Options.Create(new WorkdayConfig
                {
                    DefaultLanguageCode = "en-US",
                    Auth = new WorkdayAuth
                    {
                        ClientId = "client",
                        ClientSecret = "secret"
                    },
                    RefreshTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["en-US"] = "refresh"
                    },
                    Endpoints = new WorkdayEndpoints
                    {
                        ServiceBase = new Uri("https://example.test/ccx/"),
                        Tenant = "tenant",
                        Soap = new SoapConfig(),
                        Rest = new RestConfig(),
                        Raas = new RaaSConfig()
                    },
                    Mapping = new WorkdayMapping(),
                    Apply = new WorkdayApply { SourceMapping = sourceMapping },
                    LookupFilters = new WorkdayLookupFilters(),
                    XmlTemplatesRootPath = "App_Plugins/Workday",
                    JobPostingSiteId = "External"
                }));
        }

        public TestContext TestContext { get; set; }
    }
}
