using Moq;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.EasyApply;
using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;
using Ph.EasyApply.Abstractions.Models;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Tests
{
    [TestClass]
    public class SuccessFactorsApplicationProviderAdapterTests
    {
        [TestMethod]
        public async Task ValidateAsync_ThrowsNotSupported()
        {
            var adapter = CreateAdapter();

            try
            {
                await adapter.ValidateAsync("anything", new ApplicationValidationRequest(), null, TestContext.CancellationToken);
                Assert.Fail("Expected NotSupportedException.");
            }
            catch (NotSupportedException)
            {
            }
        }

        [TestMethod]
        public async Task GetStatusAsync_MapsExistingApplicationResult()
        {
            var applicationService = new Mock<ISapApplicationService>();
            applicationService
                .Setup(x => x.CheckCandidateHasAppliedAsync("123", "3140", "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ExistingApplicationCheckResult
                {
                    HasApplied = true,
                    CandidateId = "123",
                    JobReqId = "3140"
                });

            var adapter = CreateAdapter(applicationService: applicationService.Object);

            var result = await adapter.GetStatusAsync("123", "3140", "en-GB", TestContext.CancellationToken);

            Assert.IsTrue(result.HasApplied);
            Assert.AreEqual("123", result.ExistingCandidateId);
        }

        [TestMethod]
        public async Task SubmitAsync_UsesLegacyApplicationServicePath()
        {
            JobApplicationRequest? captured = null;
            var applicationService = new Mock<ISapApplicationService>();
            applicationService
                .Setup(x => x.CreateJobApplicationAsync(It.IsAny<JobApplicationRequest>(), It.IsAny<CancellationToken>()))
                .Callback<JobApplicationRequest, CancellationToken>((request, _) => captured = request)
                .ReturnsAsync(new ResponseWrapper<SapODataSingleResponse<ApplicationCreateResult>, SapODataErrorResponse>
                {
                    Success = true,
                    Model = new SapODataSingleResponse<ApplicationCreateResult>
                    {
                        Data = new ApplicationCreateResult
                        {
                            ApplicationId = "APP-1",
                            CandidateId = "CAND-1",
                            JobReqId = "3140",
                            CountryCode = "GB",
                            FirstName = "Jane",
                            LastName = "Doe",
                            ContactEmail = "jane@example.com"
                        }
                    }
                });

            var adapter = CreateAdapter(applicationService: applicationService.Object);

            var result = await adapter.SubmitAsync(new ApplicationSubmitRequest
            {
                JobId = "3140",
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "country", FieldId = "country", Value = "GB" },
                    new ApplicationSubmissionValueDto { Name = "firstName", FieldId = "firstName", Value = "Jane" },
                    new ApplicationSubmissionValueDto { Name = "lastName", FieldId = "lastName", Value = "Doe" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", FieldId = "emailAddress", Value = "jane@example.com" }
                ]
            }, null, TestContext.CancellationToken);

            Assert.IsNotNull(captured);
            Assert.AreEqual("3140", captured!.JobReqId);
            Assert.AreEqual("APP-1", result.SubmissionId);
            Assert.AreEqual("CAND-1", result.CandidateId);
        }

        [TestMethod]
        public async Task SubmitAsync_WhenCandidateAlreadyExistsBubblesUp_MapsToAlreadyApplied()
        {
            // When CandidateService recovery can't re-find the just-created candidate (typically
            // a SAP indexing window), the original "Candidate already exists" CandidateCreationException
            // bubbles up to the adapter. We surface it as AlreadyApplied rather than dumping the raw
            // SAP error text on the applicant — semantically the outcome is the same.
            var applicationService = new Mock<ISapApplicationService>();
            applicationService
                .Setup(x => x.CreateJobApplicationAsync(It.IsAny<JobApplicationRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new CandidateCreationException(
                    "SAP candidate create failed (Candidate). email=jane@example.com. SAP said: COE_GENERAL_SERVER_FAILURE: [COE0019]Couldn't create candidate due to return value:Candidate already exists with the index 0",
                    upstreamStatusCode: 500));

            var adapter = CreateAdapter(applicationService: applicationService.Object);

            var ex = await Assert.ThrowsExactlyAsync<ApplicationSubmissionException>(() => adapter.SubmitAsync(new ApplicationSubmitRequest
            {
                JobId = "3140",
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "country", FieldId = "country", Value = "GB" },
                    new ApplicationSubmissionValueDto { Name = "firstName", FieldId = "firstName", Value = "Jane" },
                    new ApplicationSubmissionValueDto { Name = "lastName", FieldId = "lastName", Value = "Doe" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", FieldId = "emailAddress", Value = "jane@example.com" }
                ]
            }, null, TestContext.CancellationToken));

            Assert.AreEqual(ApplicationSubmissionErrorCode.AlreadyApplied, ex.Code);
            Assert.Contains("already submitted an application for this role", ex.Message);
        }

        [TestMethod]
        public async Task SubmitAsync_WhenCandidateCreationFailsForOtherReason_StaysAsCandidateCreationFailed()
        {
            // Unrelated candidate-create errors (e.g. required-field validation) should keep
            // surfacing as CandidateCreationFailed rather than being mistaken for a duplicate.
            var applicationService = new Mock<ISapApplicationService>();
            applicationService
                .Setup(x => x.CreateJobApplicationAsync(It.IsAny<JobApplicationRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new CandidateCreationException(
                    "SAP candidate create failed (Candidate). SAP said: COE_GENERAL_BAD_REQUEST: cust_RTW required, cust_VISA required",
                    upstreamStatusCode: 400));

            var adapter = CreateAdapter(applicationService: applicationService.Object);

            var ex = await Assert.ThrowsExactlyAsync<ApplicationSubmissionException>(() => adapter.SubmitAsync(new ApplicationSubmitRequest
            {
                JobId = "3140",
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "country", FieldId = "country", Value = "GB" },
                    new ApplicationSubmissionValueDto { Name = "firstName", FieldId = "firstName", Value = "Jane" },
                    new ApplicationSubmissionValueDto { Name = "lastName", FieldId = "lastName", Value = "Doe" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", FieldId = "emailAddress", Value = "jane@example.com" }
                ]
            }, null, TestContext.CancellationToken));

            Assert.AreEqual(ApplicationSubmissionErrorCode.CandidateCreationFailed, ex.Code);
            Assert.Contains("cust_RTW required", ex.Message);
        }

        [TestMethod]
        public async Task GenerateRawPayloadAsync_ReturnsSerializedProviderPayloadIncludingResume()
        {
            var applicationService = new Mock<ISapApplicationService>();
            applicationService
                .Setup(x => x.GenerateRawJobApplicationPayloadAsync(It.IsAny<JobApplicationRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("""{"jobReqId":"3140","candidateId":"CAND-1","resume":{"fileName":"resume.pdf","fileContent":"dGVzdC1maWxl"}}""");

            var adapter = CreateAdapter(applicationService: applicationService.Object);

            var result = await adapter.GenerateRawPayloadAsync(new ApplicationSubmitRequest
            {
                JobId = "3140",
                Files =
                [
                    new ApplicationSubmissionFileDto
                    {
                        Name = "cvFile",
                        FileName = "resume.pdf",
                        ContentType = "application/pdf",
                        Base64 = "dGVzdC1maWxl"
                    }
                ],
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "country", FieldId = "country", Value = "GB" },
                    new ApplicationSubmissionValueDto { Name = "firstName", FieldId = "firstName", Value = "Jane" },
                    new ApplicationSubmissionValueDto { Name = "lastName", FieldId = "lastName", Value = "Doe" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", FieldId = "emailAddress", Value = "jane@example.com" }
                ]
            }, null, TestContext.CancellationToken);

            Assert.AreEqual("application/json", result.ContentType);
            Assert.AreEqual("json", result.Format);
            Assert.Contains(@"""resume""", result.RawPayload);
            Assert.Contains(@"""fileName"":""resume.pdf""", result.RawPayload);
            Assert.Contains(@"""fileContent"":""dGVzdC1maWxl""", result.RawPayload);
        }

        [TestMethod]
        public async Task GenerateRawPayloadAsync_UsesRealMappingPathAndIncludesResume()
        {
            var applicationService = new Mock<ISapApplicationService>();
            applicationService
                .Setup(x => x.GenerateRawJobApplicationPayloadAsync(It.IsAny<JobApplicationRequest>(), It.IsAny<CancellationToken>()))
                .Returns<JobApplicationRequest, CancellationToken>((request, _) =>
                {
                    var payload = ApplicationMapper.ToSapJobApplication(request, "CAND-1");
                    return Task.FromResult(System.Text.Json.JsonSerializer.Serialize(payload));
                });

            var adapter = CreateAdapter(applicationService: applicationService.Object);

            var result = await adapter.GenerateRawPayloadAsync(new ApplicationSubmitRequest
            {
                JobId = "3140",
                Files =
                [
                    new ApplicationSubmissionFileDto
                    {
                        Name = "cvFile",
                        FileName = "resume.pdf",
                        ContentType = "application/pdf",
                        Base64 = "dGVzdC1maWxl"
                    }
                ],
                Values =
                [
                    new ApplicationSubmissionValueDto { Name = "country", FieldId = "country", Value = "GB" },
                    new ApplicationSubmissionValueDto { Name = "firstName", FieldId = "firstName", Value = "Jane" },
                    new ApplicationSubmissionValueDto { Name = "lastName", FieldId = "lastName", Value = "Doe" },
                    new ApplicationSubmissionValueDto { Name = "emailAddress", FieldId = "emailAddress", Value = "jane@example.com" }
                ]
            }, null, TestContext.CancellationToken);

            Assert.Contains(@"""candidateId"":""CAND-1""", result.RawPayload);
            Assert.Contains(@"""resume""", result.RawPayload);
            Assert.Contains(@"""fileName"":""resume.pdf""", result.RawPayload);
            Assert.Contains(@"""fileContent"":""dGVzdC1maWxl""", result.RawPayload);
        }

        [TestMethod]
        public async Task ResolveLookupAsync_WhenParentValueSourceIsExternalCode_ResolvesParentOptionExternalCode()
        {
            var pickListService = new Mock<ISuccessFactorsPickListService>(MockBehavior.Strict);
            pickListService
                .Setup(x => x.GetPicklistOptionByIdAsync("55613", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PicklistOption
                {
                    Id = "55613",
                    ExternalCode = "NORTH_WEST"
                });
            pickListService
                .Setup(x => x.GetPicklistLabelsAsync(
                    "County_GBR_RCM",
                    "en_GB",
                    "ACTIVE",
                    "NORTH_WEST",
                    null,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    new PicklistLabel
                    {
                        Label = "Cheshire",
                        PicklistOption = new PicklistOption
                        {
                            Id = "87644",
                            SortOrder = 1
                        }
                    }
                ]);

            var extras = new SuccessFactorsExtraFieldsConfig
            {
                Picklists =
                {
                    new SuccessFactorsExtraPicklistDefinition
                    {
                        DataSourceRef = "areasOfUk",
                        PicklistId = "STATE_GBR"
                    },
                    new SuccessFactorsExtraPicklistDefinition
                    {
                        DataSourceRef = "candidateCounties",
                        PicklistId = "County_GBR_RCM",
                        ParentFieldId = "areaOfUK",
                        ParentValueSource = SuccessFactorsExtraPicklistDefinition.ParentValueSourceExternalCode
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
                                FieldId = "areaOfUK",
                                SapField = "areaOfUK",
                                DataSourceRef = "areasOfUk"
                            }
                        }
                    }
                }
            };

            var adapter = CreateAdapter(pickListService: pickListService.Object, extras: extras);

            var result = await adapter.ResolveLookupAsync(
                "candidateCounties",
                new ApplicationLookupRequest
                {
                    Parameters = new Dictionary<string, string?>
                    {
                        ["parentCode"] = "55613"
                    }
                },
                "en-GB",
                TestContext.CancellationToken);

            Assert.AreEqual("87644", result.Options.Single().Value);
            Assert.AreEqual("Cheshire", result.Options.Single().Label);
        }

        public TestContext TestContext { get; set; } = null!;

        private static SuccessFactorsApplicationProviderAdapter CreateAdapter(
            ISuccessFactorsPickListService? pickListService = null,
            ISapApplicationService? applicationService = null,
            SuccessFactorsExtraFieldsConfig? extras = null)
        {
            return new SuccessFactorsApplicationProviderAdapter(
                formBuilder: null!,
                submissionMapper: SubmissionMapperTestFactory.Create(),
                pickListService: pickListService ?? Mock.Of<ISuccessFactorsPickListService>(),
                applicationService: applicationService ?? Mock.Of<ISapApplicationService>(),
                extrasOptions: Options.Create(extras ?? new SuccessFactorsExtraFieldsConfig()));
        }
    }
}
