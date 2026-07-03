using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Rest;
using Ph.Ats.WorkdayDirect.Rest.Models.Report.JobPostingSupplementary;
using Ph.Ats.WorkdayDirect.Services;
using Ph.SignalR.Hubs;

namespace Ph.Ats.WorkdayDirect.Tests.Services
{
    [TestClass]
    public sealed class JobPostingSupplementaryServiceTests
    {
        [TestMethod]
        public async Task GetReportAsync_WhenReportNotConfigured_ReturnsEmptyReportWithoutCallingRestClient()
        {
            var restClient = new Mock<IWorkdayRestClient>(MockBehavior.Strict);
            var hub = new Mock<IImportHubClientService>();
            using var memoryCache = new MemoryCache(new MemoryCacheOptions());

            var service = CreateService(restClient, hub, memoryCache, jobPostingSupplementaryReport: null);

            var result = await service.GetReportAsync(languageCode: "en", useCache: false, TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.IsEmpty(result.Entries);
            restClient.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GetByJobReqIdAsync_WhenReportNotConfigured_ReturnsNullWithoutCallingRestClient()
        {
            var restClient = new Mock<IWorkdayRestClient>(MockBehavior.Strict);
            var hub = new Mock<IImportHubClientService>();
            using var memoryCache = new MemoryCache(new MemoryCacheOptions());

            var service = CreateService(restClient, hub, memoryCache, jobPostingSupplementaryReport: null);

            var result = await service.GetByJobReqIdAsync("R-00001", languageCode: "en", useCache: false, TestContext.CancellationToken);

            Assert.IsNull(result);
            restClient.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GetReportAsync_WhenReportConfigured_CallsRestClientAndReturnsData()
        {
            var reportUri = new Uri("https://example.test/ccx/service/customreport2/tenant/Job_Posting_Supplementary");

            var restClient = new Mock<IWorkdayRestClient>(MockBehavior.Strict);
            restClient
                .Setup(x => x.GetXml<JobPostingSupplementaryReport>(
                    It.IsAny<Uri>(),
                    "en",
                    It.IsAny<string?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RestResponse<JobPostingSupplementaryReport>
                {
                    Endpoint = reportUri,
                    HasData = true,
                    Data = new JobPostingSupplementaryReport
                    {
                        Entries =
                        [
                            new JobPostingSupplementaryEntry
                            {
                                JobRequisitionGroup = new JobRequisitionGroup { JobReqId = "R-00001" }
                            }
                        ]
                    }
                });

            var hub = new Mock<IImportHubClientService>();
            using var memoryCache = new MemoryCache(new MemoryCacheOptions());

            var service = CreateService(restClient, hub, memoryCache, jobPostingSupplementaryReport: reportUri);

            var result = await service.GetReportAsync(languageCode: "en", useCache: false, TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.HasCount(1, result.Entries);
            Assert.AreEqual("R-00001", result.Entries[0].JobRequisitionGroup.JobReqId);
            restClient.Verify(x => x.GetXml<JobPostingSupplementaryReport>(
                It.IsAny<Uri>(),
                "en",
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        private static JobPostingSupplementaryService CreateService(
            Mock<IWorkdayRestClient> restClient,
            Mock<IImportHubClientService> hub,
            IMemoryCache memoryCache,
            Uri? jobPostingSupplementaryReport)
        {
            var endpoints = new WorkdayEndpoints
            {
                ServiceBase = new Uri("https://example.test/ccx/"),
                Tenant = "tenant",
                Soap = new SoapConfig(),
                Rest = new RestConfig(),
                Raas = new RaaSConfig
                {
                    JobPostingSupplementaryReport = jobPostingSupplementaryReport
                }
            };

            endpoints.Freeze();

            var config = new WorkdayConfig
            {
                DefaultLanguageCode = "en",
                Auth = new WorkdayAuth
                {
                    ClientId = "client",
                    ClientSecret = "secret"
                },
                RefreshTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["en"] = "refresh"
                },
                Endpoints = endpoints,
                Mapping = new WorkdayMapping(),
                Apply = new WorkdayApply(),
                LookupFilters = new WorkdayLookupFilters(),
                XmlTemplatesRootPath = "App_Plugins/Workday",
                JobPostingSiteId = "External"
            };

            return new JobPostingSupplementaryService(
                restClient.Object,
                Options.Create(config),
                hub.Object,
                memoryCache);
        }

        public TestContext TestContext { get; set; } = null!;
    }
}
