using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.HttpRest;
using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;
using Ph.BasePackage.Models;
using Ph.Rest;
using Ph.SignalR.Hubs;

namespace Ph.Ats.SuccessFactors.Tests
{
    [TestClass]
    public class ApplicationCheckTests
    {
        [TestMethod]
        public async Task CheckCandidateHasAppliedAsync_WhenMatchFound_ReturnsRichResult()
        {
            var service = new TestableApplicationService(CreateConfig())
            {
                ExistingApplication = new ExistingJobApplicationMatch
                {
                    ApplicationId = "6585",
                    CandidateId = "6843",
                    JobReqId = "3140",
                    Status = "Open",
                    AppStatusSetItemId = "722"
                }
            };

            var result = await service.CheckCandidateHasAppliedAsync("6843", "3140", cancellationToken: TestContext.CancellationToken);

            Assert.IsTrue(result.HasApplied);
            Assert.AreEqual("6585", result.ApplicationId);
            Assert.AreEqual("6843", result.CandidateId);
            Assert.AreEqual("3140", result.JobReqId);
            Assert.AreEqual("Open", result.Status);
            Assert.AreEqual("722", result.AppStatusSetItemId);
        }

        [TestMethod]
        public async Task CheckCandidateHasAppliedAsync_WhenNoMatchFound_ReturnsFalse()
        {
            var service = new TestableApplicationService(CreateConfig())
            {
                ExistingApplication = null
            };

            var result = await service.CheckCandidateHasAppliedAsync("6843", "3140", cancellationToken: TestContext.CancellationToken);

            Assert.IsFalse(result.HasApplied);
            Assert.IsNull(result.ApplicationId);
            Assert.IsNull(result.Status);
        }

        [TestMethod]
        public async Task CheckCandidateHasAppliedAsync_BuildsExpectedSingleQueryAndEscapesValues()
        {
            var service = new TestableApplicationService(CreateConfig())
            {
                ExistingApplication = null
            };

            await service.CheckCandidateHasAppliedAsync("68'43", "31'40", locale: "en-GB", TestContext.CancellationToken);

            Assert.IsNotNull(service.CapturedQuery);
            Assert.AreEqual("applicationId,candidateId,jobReqId,status,appStatusSetItemId", service.CapturedQuery["$select"].ToString());
            Assert.AreEqual("1", service.CapturedQuery["$top"].ToString());
            Assert.AreEqual("candidateId eq '68''43' and jobReqId eq '31''40'", service.CapturedQuery["$filter"].ToString());
        }

        [TestMethod]
        public async Task CheckCandidateHasAppliedAsync_WhenCandidateIdBlank_ThrowsArgumentException()
        {
            var service = new TestableApplicationService(CreateConfig());

            await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.CheckCandidateHasAppliedAsync("", "3140", cancellationToken: TestContext.CancellationToken));
        }

        [TestMethod]
        public async Task CheckCandidateHasAppliedAsync_WhenJobIdBlank_ThrowsArgumentException()
        {
            var service = new TestableApplicationService(CreateConfig());

            await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.CheckCandidateHasAppliedAsync("6843", " ", cancellationToken: TestContext.CancellationToken));
        }

        [TestMethod]
        public async Task MockApplicationService_WhenApplicationCreated_CheckCanFindIt()
        {
            var service = new MockApplicationService(new MockCandidateService(), Options.Create(CreateConfig()));
            var application = new JobApplicationCreate
            {
                JobReqId = "3140",
                CandidateId = "6843",
                CountryCode = "GB",
                FirstName = "John",
                LastName = "Smith",
                ContactEmail = "john.smith@test.com",
                CellPhone = "07700900123"
            };

            var createResult = await service.CreateJobApplicationAsync(application, TestContext.CancellationToken);
            var check = await service.CheckCandidateHasAppliedAsync("6843", "3140", cancellationToken: TestContext.CancellationToken);

            Assert.IsTrue(createResult.Success);
            Assert.IsTrue(check.HasApplied);
            Assert.AreEqual(application.CandidateId, check.CandidateId);
            Assert.AreEqual(application.JobReqId, check.JobReqId);
            Assert.AreEqual("Open", check.Status);
        }

        [TestMethod]
        public async Task MockApplicationService_WhenNoApplicationStored_ReturnsFalse()
        {
            var service = new MockApplicationService(new MockCandidateService(), Options.Create(CreateConfig()));

            var check = await service.CheckCandidateHasAppliedAsync("6843", "3140", cancellationToken: TestContext.CancellationToken);

            Assert.IsFalse(check.HasApplied);
        }

        [TestMethod]
        public async Task CreateJobApplicationAsync_WhenResolvedCandidateAlreadyApplied_ThrowsAlreadyAppliedExceptionAndDoesNotPost()
        {
            var candidateService = new MockCandidateService(new CandidateWithAddress
            {
                CandidateId = "6843",
                FirstName = "John",
                LastName = "Smith",
                PrimaryEmail = "john.smith@test.com",
                ContactEmail = "john.smith@test.com",
                CellPhone = "07700900123",
                Country = "GB",
                CreationDateTime = DateTime.UtcNow
            });

            var service = new TestableApplicationService(CreateConfig(), candidateService)
            {
                ExistingApplication = new ExistingJobApplicationMatch
                {
                    ApplicationId = "6585",
                    CandidateId = "6843",
                    JobReqId = "3140",
                    Status = "Open",
                    AppStatusSetItemId = "722"
                }
            };

            var request = BuildRequest();

            var ex = await Assert.ThrowsExactlyAsync<AlreadyAppliedException>(() => service.CreateJobApplicationAsync(request, TestContext.CancellationToken));

            Assert.AreEqual("6585", ex.ExistingApplication.ApplicationId);
            Assert.AreEqual("6843", ex.ExistingApplication.CandidateId);
            Assert.AreEqual("3140", ex.ExistingApplication.JobReqId);
            Assert.AreEqual(0, service.CreateApplicationCallCount);
        }

        [TestMethod]
        public async Task CreateJobApplicationAsync_WhenResolvedCandidateNotAlreadyApplied_PostsApplication()
        {
            var candidateService = new MockCandidateService(new CandidateWithAddress
            {
                CandidateId = "6843",
                FirstName = "John",
                LastName = "Smith",
                PrimaryEmail = "john.smith@test.com",
                ContactEmail = "john.smith@test.com",
                CellPhone = "07700900123",
                Country = "GB",
                CreationDateTime = DateTime.UtcNow
            });

            var service = new TestableApplicationService(CreateConfig(), candidateService)
            {
                ExistingApplication = null
            };

            var response = await service.CreateJobApplicationAsync(BuildRequest(), TestContext.CancellationToken);

            Assert.IsTrue(response.Success);
            Assert.AreEqual(1, service.CreateApplicationCallCount);
        }

        [TestMethod]
        public async Task CreateJobApplicationAsync_WhenCandidateConfidenceBelowDuplicateThreshold_DoesNotRejectAsAlreadyApplied()
        {
            var candidateService = new MockCandidateService(new CandidateWithAddress
            {
                CandidateId = "6843",
                FirstName = "Jane",
                LastName = "Smith",
                PrimaryEmail = "john.smith@test.com",
                ContactEmail = "john.smith@test.com",
                CellPhone = "07700900123",
                Country = "GB",
                CreationDateTime = DateTime.UtcNow
            });

            var service = new TestableApplicationService(CreateConfig(), candidateService)
            {
                ExistingApplication = new ExistingJobApplicationMatch
                {
                    ApplicationId = "6585",
                    CandidateId = "6843",
                    JobReqId = "3140",
                    Status = "Open",
                    AppStatusSetItemId = "722"
                }
            };

            var response = await service.CreateJobApplicationAsync(BuildRequest(), TestContext.CancellationToken);

            Assert.IsTrue(response.Success);
            Assert.AreEqual(1, service.CreateApplicationCallCount);
        }

        [TestMethod]
        public async Task CreateJobApplicationAsync_WhenNewCandidateCreated_PostsApplication()
        {
            var service = new TestableApplicationService(CreateConfig(), new MockCandidateService())
            {
                ExistingApplication = null
            };

            var response = await service.CreateJobApplicationAsync(BuildRequest(), TestContext.CancellationToken);

            Assert.IsTrue(response.Success);
            Assert.AreEqual(1, service.CreateApplicationCallCount);
            Assert.IsNull(service.CapturedQuery);
        }

        private static SuccessFactorsConfig CreateConfig()
        {
            return new SuccessFactorsConfig
            {
                ApiBaseUri = new Uri("https://example.test/odata/v2/"),
                Defaults = new Defaults()
            };
        }

        private static JobApplicationRequest BuildRequest()
        {
            return new JobApplicationRequest
            {
                JobReqId = "3140",
                CountryCode = "GB",
                FirstName = "John",
                LastName = "Smith",
                ContactEmail = "john.smith@test.com",
                CellPhone = "07700900123"
            };
        }

        private sealed class TestableApplicationService : ApplicationService
        {
            public TestableApplicationService(SuccessFactorsConfig config, ISapCandidateService? candidateService = null)
                : base(
                    CreateRestClient(config),
                    Options.Create(config),
                    candidateService ?? new MockCandidateService(),
                    new NullImportHubClientService(),
                    NullLogger<ApplicationService>.Instance)
            {
            }

            public ExistingJobApplicationMatch? ExistingApplication { get; set; }

            public Dictionary<string, StringValues>? CapturedQuery { get; private set; }

            public int CreateApplicationCallCount { get; private set; }

            protected override Task<ExistingJobApplicationMatch?> GetExistingApplicationMatchAsync(Dictionary<string, StringValues> query, CancellationToken cancellationToken = default)
            {
                CapturedQuery = new Dictionary<string, StringValues>(query);
                return Task.FromResult(ExistingApplication);
            }

            public override Task<ResponseWrapper<SapODataSingleResponse<ApplicationCreateResult>, SapODataErrorResponse>> CreateJobApplicationAsync(JobApplicationCreate application, CancellationToken cancellationToken = default)
            {
                CreateApplicationCallCount++;

                return Task.FromResult(new ResponseWrapper<SapODataSingleResponse<ApplicationCreateResult>, SapODataErrorResponse>
                {
                    Success = true,
                    StatusCode = System.Net.HttpStatusCode.Created,
                    Model = new SapODataSingleResponse<ApplicationCreateResult>
                    {
                        Data = new ApplicationCreateResult
                        {
                            ApplicationId = "7001",
                            CandidateId = application.CandidateId,
                            JobReqId = application.JobReqId,
                            FirstName = application.FirstName,
                            LastName = application.LastName,
                            ContactEmail = application.ContactEmail,
                            CellPhone = application.CellPhone,
                            CountryCode = application.CountryCode
                        }
                    }
                });
            }

            private static SuccessFactorsRestClient CreateRestClient(SuccessFactorsConfig config)
            {
                var httpClient = new HttpClient();
                return new SuccessFactorsRestClient(
                    httpClient,
                    NullLogger<SuccessFactorsRestClient>.Instance,
                    Options.Create(config),
                    new EmptyTokenService());
            }
        }

        private sealed class NullImportHubClientService : IImportHubClientService
        {
            public Task SendAlertAsync(AlertModel alert, CancellationToken cancellationToken = default) => Task.CompletedTask;

            public Task SendAlertsAsync(IEnumerable<AlertModel> alerts, CancellationToken cancellationToken = default) => Task.CompletedTask;

            public Task SendErrorAlertAsync(string message, Exception? ex = null, CancellationToken cancellationToken = default) => Task.CompletedTask;

            public Task SendImportMessageAsync<TObject>(TObject item, CancellationToken cancellationToken = default) => Task.CompletedTask;

            public Task SendInfoAlertAsync(string message, CancellationToken cancellationToken = default) => Task.CompletedTask;

            public Task SendMessageAsync<TObject>(string name, TObject item, CancellationToken cancellationToken = default) => Task.CompletedTask;

            public Task SendSuccessAlertAsync(string message, CancellationToken cancellationToken = default) => Task.CompletedTask;

            public Task SendWarningAlertAsync(string message, CancellationToken cancellationToken = default) => Task.CompletedTask;
        }

        public TestContext TestContext { get; set; }
    }
}
