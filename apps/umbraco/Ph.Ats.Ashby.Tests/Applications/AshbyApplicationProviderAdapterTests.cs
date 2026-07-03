using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.Ashby.EasyApply;
using Ph.Ats.Ashby.Models;
using Ph.Ats.Ashby.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.Rest;

namespace Ph.Ats.Ashby.Tests.Applications
{
    [TestClass]
    public class AshbyApplicationProviderAdapterTests
    {
        [TestMethod]
        public async Task SubmitAsync_SuccessWithoutSurveys_ReturnsRedirectAndUsesResolvedApplicationId()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.SubmitApplicationForm(It.IsAny<AshbyApplicationFormPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbySubmitResponse { SubmittedFormInstanceId = "sfid-1" }
                });
            formService
                .Setup(x => x.GetApplicationInfo("sfid-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbyApplicationInfo>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbyApplicationInfo { Id = "app-1", CandidateId = "cand-1" }
                });

            var adapter = CreateAdapter(formService);

            var result = await adapter.SubmitAsync(BasicRequest(), null, CancellationToken.None);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("redirect", result.NextAction);
            Assert.AreEqual("app-1", result.ApplicationId);
            formService.Verify(x => x.GetApplicationInfo("sfid-1", It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task SubmitAsync_BlockedTrue_ThrowsAlreadyApplied()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.SubmitApplicationForm(It.IsAny<AshbyApplicationFormPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbySubmitResponse
                    {
                        SubmittedFormInstanceId = "sfid-1",
                        Blocked = true,
                        BlockMessageForCandidateHtml = "You have reached your application limit."
                    }
                });

            var ex = await Assert.ThrowsExactlyAsync<ApplicationSubmissionException>(() =>
                CreateAdapter(formService).SubmitAsync(BasicRequest(), null, CancellationToken.None));

            Assert.AreEqual(ApplicationSubmissionErrorCode.AlreadyApplied, ex.Code);
            Assert.AreEqual("You have reached your application limit.", ex.Message);
        }

        [TestMethod]
        public async Task SubmitAsync_NotPublishedError_ThrowsClosedPositionMessage()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.SubmitApplicationForm(It.IsAny<AshbyApplicationFormPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySubmitResponse>
                {
                    Success = false,
                    StatusCode = HttpStatusCode.OK,
                    ErrorMessage = "job_posting_not_published"
                });

            var ex = await Assert.ThrowsExactlyAsync<ApplicationSubmissionException>(() =>
                CreateAdapter(formService).SubmitAsync(BasicRequest(), null, CancellationToken.None));

            Assert.AreEqual(ApplicationSubmissionErrorCode.InvalidRequest, ex.Code);
            Assert.AreEqual("Sorry, this position has closed and is no longer accepting applications.", ex.Message);
        }

        [TestMethod]
        public async Task SubmitAsync_GenericFailure_ThrowsUpstreamSubmitFailed()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.SubmitApplicationForm(It.IsAny<AshbyApplicationFormPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySubmitResponse>
                {
                    Success = false,
                    StatusCode = HttpStatusCode.BadRequest,
                    ErrorMessage = "Unexpected validation error"
                });

            var ex = await Assert.ThrowsExactlyAsync<ApplicationSubmissionException>(() =>
                CreateAdapter(formService).SubmitAsync(BasicRequest(), null, CancellationToken.None));

            Assert.AreEqual(ApplicationSubmissionErrorCode.UpstreamSubmitFailed, ex.Code);
        }

        [TestMethod]
        public async Task SubmitAsync_WithSurveys_ResolvesIdsViaApplicationInfoAndFansOutSurveySubmissions()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.SubmitApplicationForm(It.IsAny<AshbyApplicationFormPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbySubmitResponse
                    {
                        SubmittedFormInstance = new AshbySubmittedFormInstance { Id = "sfid-1" }
                    }
                });
            formService
                .Setup(x => x.GetApplicationInfo("sfid-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbyApplicationInfo>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbyApplicationInfo { Id = "app-1", CandidateId = "cand-1" }
                });
            formService
                .Setup(x => x.SubmitSurvey("app-1", "cand-1", It.IsAny<AshbySurveyPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySurveySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbySurveySubmitResponse()
                });

            var adapter = CreateAdapter(formService);

            var result = await adapter.SubmitAsync(RequestWithSurvey(), null, CancellationToken.None);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("app-1", result.ApplicationId);
            Assert.AreEqual("cand-1", result.CandidateId);
            formService.Verify(x => x.SubmitSurvey("app-1", "cand-1", It.IsAny<AshbySurveyPayload>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task SubmitAsync_WithSurveysAndMissingSubmittedFormInstanceId_ThrowsUpstreamSubmitFailed()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.SubmitApplicationForm(It.IsAny<AshbyApplicationFormPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Json = """{"success":true,"results":{}}""",
                    Model = new AshbySubmitResponse()
                });

            var ex = await Assert.ThrowsExactlyAsync<ApplicationSubmissionException>(() =>
                CreateAdapter(formService).SubmitAsync(RequestWithSurvey(), null, CancellationToken.None));

            Assert.AreEqual(ApplicationSubmissionErrorCode.UpstreamSubmitFailed, ex.Code);
            StringAssert.Contains(ex.Message, "submittedFormInstanceId");
            formService.Verify(x => x.GetApplicationInfo(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task SubmitAsync_SurveySubmissionFails_LogsButStillReturnsSuccess()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.SubmitApplicationForm(It.IsAny<AshbyApplicationFormPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbySubmitResponse { SubmittedFormInstanceId = "sfid-1" }
                });
            formService
                .Setup(x => x.GetApplicationInfo("sfid-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbyApplicationInfo>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbyApplicationInfo { Id = "app-1", CandidateId = "cand-1" }
                });
            formService
                .Setup(x => x.SubmitSurvey("app-1", "cand-1", It.IsAny<AshbySurveyPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySurveySubmitResponse>
                {
                    Success = false,
                    StatusCode = HttpStatusCode.BadRequest,
                    ErrorMessage = "boom"
                });

            var result = await CreateAdapter(formService).SubmitAsync(RequestWithSurvey(), null, CancellationToken.None);

            Assert.IsTrue(result.Success);
        }

        [TestMethod]
        public async Task SubmitAsync_ApplicationInfoSubmittedFormInstanceNotFound_RetriesBeforeSubmittingSurveys()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.SubmitApplicationForm(It.IsAny<AshbyApplicationFormPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbySubmitResponse { SubmittedFormInstanceId = "sfid-1" }
                });
            formService
                .SetupSequence(x => x.GetApplicationInfo("sfid-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbyApplicationInfo>
                {
                    Success = false,
                    StatusCode = HttpStatusCode.OK,
                    ErrorMessage = "submitted_form_instance_not_found"
                })
                .ReturnsAsync(new ResponseWrapper<AshbyApplicationInfo>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbyApplicationInfo { Id = "app-1", CandidateId = "cand-1" }
                });
            formService
                .Setup(x => x.SubmitSurvey("app-1", "cand-1", It.IsAny<AshbySurveyPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySurveySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbySurveySubmitResponse()
                });

            var result = await CreateAdapter(formService).SubmitAsync(RequestWithSurvey(), null, CancellationToken.None);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("app-1", result.ApplicationId);
            formService.Verify(x => x.GetApplicationInfo("sfid-1", It.IsAny<CancellationToken>()), Times.Exactly(2));
            formService.Verify(x => x.SubmitSurvey("app-1", "cand-1", It.IsAny<AshbySurveyPayload>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task SubmitAsync_ApplicationInfoMissingCandidateId_SkipsSurveySubmissions()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.SubmitApplicationForm(It.IsAny<AshbyApplicationFormPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbySubmitResponse { SubmittedFormInstanceId = "sfid-1" }
                });
            formService
                .Setup(x => x.GetApplicationInfo("sfid-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbyApplicationInfo>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbyApplicationInfo { Id = "app-1", CandidateId = string.Empty }
                });

            var result = await CreateAdapter(formService).SubmitAsync(RequestWithSurvey(), null, CancellationToken.None);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("app-1", result.ApplicationId);
            Assert.AreEqual(string.Empty, result.CandidateId);
            formService.Verify(x => x.SubmitSurvey(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<AshbySurveyPayload>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task SubmitAsync_ApplicationInfoNestedCandidate_UsesCandidateIdForSurveySubmissions()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.SubmitApplicationForm(It.IsAny<AshbyApplicationFormPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbySubmitResponse { SubmittedFormInstanceId = "sfid-1" }
                });
            formService
                .Setup(x => x.GetApplicationInfo("sfid-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbyApplicationInfo>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbyApplicationInfo
                    {
                        Id = "app-1",
                        Candidate = new AshbyApplicationCandidateInfo { Id = "cand-1" }
                    }
                });
            formService
                .Setup(x => x.SubmitSurvey("app-1", "cand-1", It.IsAny<AshbySurveyPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySurveySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbySurveySubmitResponse()
                });

            var result = await CreateAdapter(formService).SubmitAsync(RequestWithSurvey(), null, CancellationToken.None);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("app-1", result.ApplicationId);
            Assert.AreEqual("cand-1", result.CandidateId);
            formService.Verify(x => x.SubmitSurvey("app-1", "cand-1", It.IsAny<AshbySurveyPayload>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task SubmitAsync_ApplicationInfoFails_StillReturnsSuccessUsingFormInstanceId()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.SubmitApplicationForm(It.IsAny<AshbyApplicationFormPayload>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbySubmitResponse>
                {
                    Success = true,
                    StatusCode = HttpStatusCode.OK,
                    Model = new AshbySubmitResponse { SubmittedFormInstanceId = "sfid-1" }
                });
            formService
                .Setup(x => x.GetApplicationInfo("sfid-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbyApplicationInfo>
                {
                    Success = false,
                    StatusCode = HttpStatusCode.BadRequest,
                    ErrorMessage = "boom"
                });

            var result = await CreateAdapter(formService).SubmitAsync(RequestWithSurvey(), null, CancellationToken.None);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("sfid-1", result.ApplicationId);
            formService.Verify(x => x.SubmitSurvey(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<AshbySurveyPayload>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task ValidateAsync_ThrowsNotSupported()
        {
            var adapter = CreateAdapter(new Mock<IAshbyFormService>(MockBehavior.Loose));
            await Assert.ThrowsExactlyAsync<NotSupportedException>(() =>
                adapter.ValidateAsync("any", new ApplicationValidationRequest(), null, CancellationToken.None));
        }

        [TestMethod]
        public async Task GenerateRawPayloadAsync_ReturnsDiagnosticJson()
        {
            var adapter = CreateAdapter(new Mock<IAshbyFormService>(MockBehavior.Loose));
            var result = await adapter.GenerateRawPayloadAsync(BasicRequest(), null, CancellationToken.None);

            Assert.AreEqual("application/json", result.ContentType);
            Assert.AreEqual("json", result.Format);
            StringAssert.Contains(result.RawPayload, "applicationForm.submit");
        }

        private static AshbyApplicationProviderAdapter CreateAdapter(Mock<IAshbyFormService> formService)
        {
            var builder = new AshbyApplicationFormBuilder(
                Options.Create(new FeaturesConfig()),
                AshbyTestData.CreateDictionaryFactory(),
                NullLogger<AshbyApplicationFormBuilder>.Instance);

            return new AshbyApplicationProviderAdapter(
                builder,
                new AshbyApplicationSubmissionMapper(),
                formService.Object,
                NullLogger<AshbyApplicationProviderAdapter>.Instance);
        }

        private static ApplicationSubmitRequest BasicRequest() => new()
        {
            JobId = "job-1",
            FormId = "ashby-job-1",
            Values =
            [
                new ApplicationSubmissionValueDto
                {
                    FieldId = "name-id",
                    Name = "_systemfield_name",
                    Value = "Jane",
                    QuestionMetadata = new ApplicationQuestionMetadataDto
                    {
                        QuestionKey = "_systemfield_name",
                        QuestionType = "String"
                    }
                }
            ]
        };

        private static ApplicationSubmitRequest RequestWithSurvey() => new()
        {
            JobId = "job-1",
            FormId = "ashby-job-1",
            Values =
            [
                new ApplicationSubmissionValueDto
                {
                    FieldId = "name-id",
                    Name = "_systemfield_name",
                    Value = "Jane",
                    QuestionMetadata = new ApplicationQuestionMetadataDto { QuestionKey = "_systemfield_name", QuestionType = "String" }
                },
                new ApplicationSubmissionValueDto
                {
                    FieldId = "eeo-gender-id",
                    Name = "_eeo_gender",
                    Value = "nb",
                    QuestionMetadata = new ApplicationQuestionMetadataDto
                    {
                        QuestionKey = "eeo-gender-id",
                        QuestionSetKey = "survey-eeo-id",
                        QuestionType = "ValueSelect"
                    }
                }
            ]
        };
    }
}
