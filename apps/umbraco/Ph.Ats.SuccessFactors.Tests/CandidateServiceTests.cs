using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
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
    public class CandidateServiceTests
    {
        [TestMethod]
        public async Task FindOrCreateCandidateAsync_WhenExistingCandidateFound_ReusesExistingAndDoesNotCreate()
        {
            var existing = new CandidateWithAddress
            {
                CandidateId = "4927",
                FirstName = "Jane",
                LastName = "Existing",
                ContactEmail = "jane@example.com",
                PrimaryEmail = "jane@example.com",
                CellPhone = "07700900123",
                Country = "GB",
                CreationDateTime = DateTime.UtcNow
            };

            var service = new TestableCandidateService(CreateConfig())
            {
                MatchResult = new CandidateMatchResult
                {
                    Candidate = existing,
                    ConfidenceScore = CandidateMatchRules.DuplicateThreshold
                }
            };

            var candidate = BuildCandidateCreate();

            var result = await service.FindOrCreateCandidateAsync(candidate, candidateId: null, TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.AreEqual("4927", result.CandidateId);
            Assert.AreEqual(0, service.CreateCallCount);
            Assert.AreEqual(1, service.ResolveMatchCallCount);
        }

        [TestMethod]
        public async Task FindOrCreateCandidateAsync_WhenNoExistingCandidate_CreatesCandidateWithDefaults()
        {
            var service = new TestableCandidateService(CreateConfig(candidateTag: "Happydance", partnerSource: "PARTNER-123"))
            {
                MatchResult = null,
                CreateResponse = SuccessResponse("6608")
            };

            var candidate = BuildCandidateCreate();

            var result = await service.FindOrCreateCandidateAsync(candidate, candidateId: null, TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.AreEqual("6608", result.CandidateId);
            Assert.AreEqual(1, service.CreateCallCount);
            Assert.IsNotNull(service.CreatedCandidate);
            Assert.AreEqual("PARTNER-123", service.CreatedCandidate.PartnerSource);
            Assert.IsNotNull(service.CreatedCandidate.Tags);
            Assert.HasCount(1, service.CreatedCandidate.Tags);
            Assert.AreEqual("Happydance", service.CreatedCandidate.Tags[0].Label);
            Assert.AreEqual(candidate.Resume?.FileName, service.CreatedCandidate.Resume?.FileName);
        }

        [TestMethod]
        public async Task FindOrCreateCandidateAsync_WhenCandidateTaggingDisabled_DoesNotCreateCandidateWithTags()
        {
            var service = new TestableCandidateService(CreateConfig(candidateTag: "Happydance", candidateTaggingEnabled: false))
            {
                MatchResult = null,
                CreateResponse = SuccessResponse("6608")
            };

            var candidate = BuildCandidateCreate();

            var result = await service.FindOrCreateCandidateAsync(candidate, candidateId: null, TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.AreEqual("6608", result.CandidateId);
            Assert.AreEqual(1, service.CreateCallCount);
            Assert.IsNotNull(service.CreatedCandidate);
            Assert.IsNull(service.CreatedCandidate.Tags);
        }

        [TestMethod]
        public async Task FindOrCreateCandidateAsync_WhenCreateFails_ThrowsExceptionWithDiagnostics()
        {
            var service = new TestableCandidateService(CreateConfig())
            {
                MatchResult = null,
                CreateResponse = ErrorResponse(HttpStatusCode.BadRequest, "BadRequestException", "address is required by candidate profile")
            };

            var candidate = BuildCandidateCreate();

            CandidateCreationException? ex = null;

            try
            {
                await service.FindOrCreateCandidateAsync(candidate, candidateId: null, TestContext.CancellationToken);
            }
            catch (CandidateCreationException caught)
            {
                ex = caught;
            }

            Assert.IsNotNull(ex);

            Assert.Contains("SAP candidate create failed (Candidate)", ex.Message);
            Assert.Contains("hasResume=True", ex.Message);
            Assert.Contains("educationCount=1", ex.Message);
            Assert.Contains("workExperienceCount=1", ex.Message);
            Assert.Contains("address is required by candidate profile", ex.Message);
            Assert.AreEqual((int)HttpStatusCode.BadRequest, ex.UpstreamStatusCode);
        }

        [TestMethod]
        public async Task FindOrCreateCandidateAsync_WhenCandidateIdProvidedAndStrictMiss_DoesNotFallbackToLooseMatch()
        {
            var service = new TestableCandidateService(CreateConfig())
            {
                MatchResult = new CandidateMatchResult
                {
                    Candidate = null,
                    ConfidenceScore = CandidateMatchRules.MinimumConfidenceScore,
                    IsDisqualified = true,
                    Reason = "Explicit candidateId did not match any candidate returned for the supplied email."
                },
                CreateResponse = SuccessResponse("6608")
            };

            var result = await service.FindOrCreateCandidateAsync(BuildCandidateCreate(), candidateId: "missing-id", TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.AreEqual("6608", result.CandidateId);
            Assert.AreEqual(1, service.ResolveMatchCallCount);
            Assert.AreEqual(1, service.CreateCallCount);
        }

        [TestMethod]
        public async Task ResolveCandidateMatchAsync_WhenCandidateIdMatchesExactly_ReturnsVeryHighConfidence()
        {
            var service = new QueryCandidateService(CreateConfig())
            {
                Candidates =
                [
                    new CandidateWithAddress
                    {
                        CandidateId = "4927",
                        FirstName = "John",
                        LastName = "Smith",
                        ContactEmail = "john.smith@test.com",
                        PrimaryEmail = "john.smith@test.com",
                        Country = "GB",
                        CreationDateTime = DateTime.UtcNow
                    }
                ]
            };

            var result = await service.EvaluateMatchAsync(new CandidateFindRequest(
                Email: "john.smith@test.com",
                CandidateId: "4927"), TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.AreEqual(100, result.ConfidenceScore);
            Assert.IsTrue(result.Signals.ExactCandidateIdMatch);
        }

        [TestMethod]
        public async Task ResolveCandidateMatchAsync_WhenPhoneAndLastNameMatch_ReturnsHighConfidence()
        {
            var service = new QueryCandidateService(CreateConfig())
            {
                Candidates =
                [
                    new CandidateWithAddress
                    {
                        CandidateId = "4927",
                        FirstName = "John",
                        LastName = "Smith",
                        ContactEmail = "john.smith@test.com",
                        PrimaryEmail = "john.smith@test.com",
                        CellPhone = "07700 900123",
                        Country = "GB",
                        CreationDateTime = DateTime.UtcNow
                    }
                ]
            };

            var result = await service.EvaluateMatchAsync(new CandidateFindRequest(
                Email: "john.smith@test.com",
                LastName: "Smith",
                CellPhone: "07700900123"), TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.IsGreaterThanOrEqualTo(CandidateMatchRules.ReuseThreshold, result.ConfidenceScore);
            Assert.IsTrue(result.Signals.PhoneMatch);
            Assert.IsTrue(result.Signals.ExactLastNameMatch);
        }

        [TestMethod]
        public async Task ResolveCandidateMatchAsync_WhenOnlyFirstNameMatches_ReturnsLowConfidence()
        {
            var service = new QueryCandidateService(CreateConfig())
            {
                Candidates =
                [
                    new CandidateWithAddress
                    {
                        CandidateId = "1001",
                        FirstName = "John",
                        LastName = "Alpha",
                        ContactEmail = "john.smith@test.com",
                        PrimaryEmail = "john.smith@test.com",
                        Country = "GB",
                        CreationDateTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                    },
                    new CandidateWithAddress
                    {
                        CandidateId = "1002",
                        FirstName = "James",
                        LastName = "Beta",
                        ContactEmail = "john.smith@test.com",
                        PrimaryEmail = "john.smith@test.com",
                        Country = "GB",
                        CreationDateTime = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)
                    }
                ]
            };

            var result = await service.EvaluateMatchAsync(new CandidateFindRequest(
                Email: "john.smith@test.com",
                FirstName: "John"), TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.IsLessThan(CandidateMatchRules.ReuseThreshold, result.ConfidenceScore);
        }

        [TestMethod]
        public async Task FindCandidateAsync_WhenMultipleEmailMatchesAndSimilarEvidence_IsAmbiguous()
        {
            var service = new QueryCandidateService(CreateConfig())
            {
                Candidates =
                [
                    new CandidateWithAddress
                    {
                        CandidateId = "1001",
                        FirstName = "John",
                        LastName = "Smith",
                        ContactEmail = "john.other@test.com",
                        PrimaryEmail = "john.smith@test.com",
                        CellPhone = "07700900123",
                        Country = "GB",
                        CreationDateTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                    },
                    new CandidateWithAddress
                    {
                        CandidateId = "1002",
                        FirstName = "John",
                        LastName = "Smith",
                        ContactEmail = "john.smith@test.com",
                        PrimaryEmail = "john.smith@test.com",
                        CellPhone = "07700900123",
                        Country = "GB",
                        CreationDateTime = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)
                    }
                ]
            };

            var result = await service.FindCandidateAsync(new CandidateFindRequest(
                Email: "john.smith@test.com",
                LastName: "Smith",
                CellPhone: "07700900123"), cancellationToken: TestContext.CancellationToken);

            Assert.IsNull(result);
        }

        [TestMethod]
        public async Task ResolveCandidateAsync_WhenConfidenceBetweenReuseAndDuplicateThresholds_ReusesButDoesNotEnableDuplicateCheck()
        {
            var service = new QueryCandidateService(CreateConfig())
            {
                Candidates =
                [
                    new CandidateWithAddress
                    {
                        CandidateId = "4927",
                        FirstName = "Jane",
                        LastName = "Smith",
                        ContactEmail = "john.smith@test.com",
                        PrimaryEmail = "john.smith@test.com",
                        CellPhone = "07700900123",
                        Country = "GB",
                        CreationDateTime = DateTime.UtcNow
                    }
                ]
            };

            var result = await service.ResolveCandidateAsync(BuildCandidateCreate(), candidateId: null, TestContext.CancellationToken);

            Assert.IsTrue(result.ReusedExistingCandidate);
            Assert.IsGreaterThanOrEqualTo(CandidateMatchRules.ReuseThreshold, result.ConfidenceScore);
            Assert.IsLessThan(CandidateMatchRules.DuplicateThreshold, result.ConfidenceScore);
            Assert.IsFalse(result.EligibleForDuplicateCheck);
        }

        [TestMethod]
        public async Task ResolveCandidateAsync_WhenCreateReportsCandidateAlreadyExists_RecoversExactNameMatchBelowReuseThreshold()
        {
            var existing = new CandidateWithAddress
            {
                CandidateId = "4927",
                FirstName = "John",
                LastName = "Smith",
                ContactEmail = "john.smith@test.com",
                PrimaryEmail = "john.smith@test.com",
                Country = "GB",
                CreationDateTime = DateTime.UtcNow
            };

            var service = new TestableCandidateService(CreateConfig())
            {
                MatchResults = new Queue<CandidateMatchResult?>([
                    new CandidateMatchResult
                    {
                        Candidate = existing,
                        ConfidenceScore = CandidateMatchRules.ExactFirstNameScore +
                                          CandidateMatchRules.ExactLastNameScore +
                                          CandidateMatchRules.MatchingEmailFieldsScore,
                        Signals = new CandidateMatchSignals
                        {
                            ExactFirstNameMatch = true,
                            ExactLastNameMatch = true,
                            MatchingEmailFields = true
                        }
                    },
                    new CandidateMatchResult
                    {
                        Candidate = existing,
                        ConfidenceScore = CandidateMatchRules.ExactFirstNameScore +
                                          CandidateMatchRules.ExactLastNameScore +
                                          CandidateMatchRules.MatchingEmailFieldsScore,
                        Signals = new CandidateMatchSignals
                        {
                            ExactFirstNameMatch = true,
                            ExactLastNameMatch = true,
                            MatchingEmailFields = true
                        }
                    }
                ]),
                CreateResponse = ErrorResponse(
                    HttpStatusCode.InternalServerError,
                    "COE_GENERAL_SERVER_FAILURE",
                    "[COE0019]Couldn't create candidate due to return value:Candidate already exists with the index 0")
            };

            var result = await service.ResolveCandidateAsync(BuildCandidateCreate(), candidateId: null, TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.AreEqual("4927", result.Candidate.CandidateId);
            Assert.IsTrue(result.ReusedExistingCandidate);
            // Recovery path always enables the duplicate-application check downstream, even
            // when the local confidence score is below the DuplicateThreshold. SAP itself
            // just told us the candidate already exists, so the dup-check is the right
            // gate for surfacing a clean "already applied" message to the applicant.
            Assert.IsTrue(result.EligibleForDuplicateCheck);
            Assert.AreEqual(1, service.CreateCallCount);
            Assert.AreEqual(2, service.ResolveMatchCallCount);
        }

        [TestMethod]
        public async Task ResolveCandidateAsync_WhenCreateReportsCandidateAlreadyExists_DoesNotRecoverPartialNameMatchBelowReuseThreshold()
        {
            var existing = new CandidateWithAddress
            {
                CandidateId = "4927",
                FirstName = "Johnny",
                LastName = "Smith",
                ContactEmail = "john.smith@test.com",
                PrimaryEmail = "john.smith@test.com",
                Country = "GB",
                CreationDateTime = DateTime.UtcNow
            };

            var service = new TestableCandidateService(CreateConfig())
            {
                MatchResults = new Queue<CandidateMatchResult?>([
                    new CandidateMatchResult
                    {
                        Candidate = existing,
                        ConfidenceScore = CandidateMatchRules.ExactLastNameScore +
                                          CandidateMatchRules.MatchingEmailFieldsScore,
                        Signals = new CandidateMatchSignals
                        {
                            ExactLastNameMatch = true,
                            MatchingEmailFields = true
                        }
                    },
                    new CandidateMatchResult
                    {
                        Candidate = existing,
                        ConfidenceScore = CandidateMatchRules.ExactLastNameScore +
                                          CandidateMatchRules.MatchingEmailFieldsScore,
                        Signals = new CandidateMatchSignals
                        {
                            ExactLastNameMatch = true,
                            MatchingEmailFields = true
                        }
                    }
                ]),
                CreateResponse = ErrorResponse(
                    HttpStatusCode.InternalServerError,
                    "COE_GENERAL_SERVER_FAILURE",
                    "[COE0019]Couldn't create candidate due to return value:Candidate already exists with the index 0")
            };

            await Assert.ThrowsExactlyAsync<CandidateCreationException>(
                () => service.ResolveCandidateAsync(BuildCandidateCreate(), candidateId: null, TestContext.CancellationToken));
        }

        private static SuccessFactorsConfig CreateConfig(string? candidateTag = null, string? partnerSource = null, bool candidateTaggingEnabled = true)
        {
            return new SuccessFactorsConfig
            {
                ApiBaseUri = new Uri("https://example.test/odata/v2/"),
                Defaults = new Defaults
                {
                    CandidateTaggingEnabled = candidateTaggingEnabled,
                    CandidateTag = candidateTag,
                    PartnerSource = partnerSource
                }
            };
        }

        private static CandidateCreate BuildCandidateCreate()
        {
            return new CandidateCreate
            {
                PrimaryEmail = "john.smith@test.com",
                FirstName = "John",
                LastName = "Smith",
                ContactEmail = "john.smith@test.com",
                CellPhone = "07700900123",
                Address = "10 Downing Street",
                City = "London",
                Zip = "SW1A 1AA",
                Country = "GB",
                AgreeToPrivacyStatement = "true",
                Resume = new SapAttachment
                {
                    FileName = "John_Smith_CV.docx",
                    FileContent = "base64-resume",
                    OwnerIdType = "CANDIDATE_ID",
                    Viewable = true
                },
                Education = new SapListWrapper<SapEducation>
                {
                    Results =
                    [
                        new SapEducation
                        {
                            School = "University of Manchester",
                            StartDate = new DateTime(2018, 9, 1),
                            EndDate = new DateTime(2021, 6, 30)
                        }
                    ]
                },
                WorkExperience = new SapListWrapper<SapWork>
                {
                    Results =
                    [
                        new SapWork
                        {
                            Employer = "Tech Solutions Ltd",
                            StartTitle = "Junior Developer",
                            StartDate = new DateTime(2021, 7, 1),
                            EndDate = new DateTime(2023, 12, 31)
                        }
                    ]
                }
            };
        }

        private static ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse> SuccessResponse(string candidateId)
        {
            return new ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse>
            {
                Success = true,
                StatusCode = HttpStatusCode.Created,
                Model = new SapODataSingleResponse<CandidateCreateResult>
                {
                    Data = new CandidateCreateResult
                    {
                        CandidateId = candidateId,
                        FirstName = "John",
                        LastName = "Smith",
                        ContactEmail = "john.smith@test.com",
                        CellPhone = "07700900123",
                        Country = "GB"
                    }
                }
            };
        }

        private static ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse> ErrorResponse(HttpStatusCode statusCode, string code, string message)
        {
            return new ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse>
            {
                Success = false,
                StatusCode = statusCode,
                StatusReason = "Bad Request",
                ErrorModel = new SapODataErrorResponse
                {
                    Error = new SapODataError
                    {
                        Code = code,
                        Message = new SapODataErrorMessage
                        {
                            Lang = "en-US",
                            Value = message
                        }
                    }
                }
            };
        }

        private sealed class TestableCandidateService : CandidateService
        {
            public TestableCandidateService(SuccessFactorsConfig config)
                : base(CreateRestClient(config), Options.Create(config), new NullImportHubClientService(), NullLogger<CandidateService>.Instance)
            {
            }

            public CandidateMatchResult? MatchResult { get; set; }

            public Queue<CandidateMatchResult?>? MatchResults { get; set; }

            public ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse>? CreateResponse { get; set; }

            public CandidateCreate? CreatedCandidate { get; private set; }

            public int CreateCallCount { get; private set; }

            public int ResolveMatchCallCount { get; private set; }

            protected override Task<CandidateMatchResult?> ResolveCandidateMatchAsync(CandidateFindRequest req, CancellationToken cancellationToken = default)
            {
                ResolveMatchCallCount++;
                return Task.FromResult(MatchResults?.Count > 0 ? MatchResults.Dequeue() : MatchResult);
            }

            public override Task<ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse>> CreateCandidateAsync(CandidateCreate candidate, CancellationToken cancellationToken = default)
            {
                CreateCallCount++;
                CreatedCandidate = candidate;

                return Task.FromResult(CreateResponse ?? throw new InvalidOperationException("CreateResponse must be configured for the test."));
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

        private sealed class QueryCandidateService : CandidateService
        {
            public QueryCandidateService(SuccessFactorsConfig config)
                : base(CreateRestClient(config), Options.Create(config), new NullImportHubClientService(), NullLogger<CandidateService>.Instance)
            {
            }

            public List<CandidateWithAddress> Candidates { get; set; } = [];

            protected override Task<List<CandidateWithAddress>> GetCandidatesByEmailAsync(string emailLower, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(Candidates);
            }

            public Task<CandidateMatchResult?> EvaluateMatchAsync(CandidateFindRequest req, CancellationToken cancellationToken = default)
            {
                return ResolveCandidateMatchAsync(req, cancellationToken);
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
