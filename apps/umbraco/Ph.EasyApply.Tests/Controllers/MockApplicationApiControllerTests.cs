using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Controllers;
using Ph.EasyApply.Api.Models;
using Ph.EasyApply.Api.Services;
using Ph.EasyApply.GenericApi.Services;
using Ph.EasyApply.Tests.TestData;

namespace Ph.EasyApply.Tests.Controllers
{
    [TestClass]
    public sealed class MockApplicationApiControllerTests
    {
        [TestMethod]
        public async Task GenerateMockSubmission_ReturnsForbidOutsideDevelopment()
        {
            var controller = CreateController(environmentName: Environments.Production);

            var result = await controller.GenerateMockSubmission("123", new MockApplicationGenerationRequest(), CancellationToken.None);

            var objectResult = result.Result as ObjectResult;
            Assert.IsNotNull(objectResult);
            Assert.AreEqual(StatusCodes.Status403Forbidden, objectResult.StatusCode);
        }

        [TestMethod]
        public async Task GenerateMockSubmission_ReturnsWrappedResponseInDevelopment()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var generator = new Mock<IApplicationMockSubmissionGenerator>(MockBehavior.Strict);
            var form = MockApplicationTestData.CreateGreenhouseForm();
            var generated = new ApplicationMockSubmissionResult
            {
                Provider = "greenhouse",
                Locale = "en-GB",
                Warnings = ["warning"],
                Submission = new ApplicationSubmitRequest
                {
                    FormId = form.FormId,
                    JobId = form.Job.JobId,
                    JobReference = form.Job.JobReference
                },
                Summary = new ApplicationMockSubmissionSummary
                {
                    SectionCount = 2,
                    GeneratedValueCount = 3,
                    GeneratedFileCount = 1,
                    RequiredFieldCount = 4,
                    GeneratedRequiredFieldCount = 4
                }
            };

            orchestrator
                .Setup(x => x.GetFormAsync("123", "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(form);

            generator
                .Setup(x => x.GenerateAsync(
                    form,
                    "en-GB",
                    MockApplicationFillMode.All,
                    It.IsAny<MockApplicationSubmissionOverrides>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(generated);

            var controller = CreateController(orchestrator, generator);

            var result = await controller.GenerateMockSubmission(
                "123",
                new MockApplicationGenerationRequest
                {
                    FillMode = "all",
                    LanguageCode = "en-GB"
                },
                CancellationToken.None);

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            var response = ok.Value as MockApplicationGenerationResponse;
            Assert.IsNotNull(response);
            Assert.AreEqual("greenhouse", response.Provider);
            Assert.AreEqual("123", response.JobId);
            Assert.AreEqual("greenhouse-123", response.FormId);
            Assert.HasCount(1, response.Warnings);
            Assert.AreEqual(3, response.Summary.GeneratedValueCount);
        }

        [TestMethod]
        public async Task SubmitMockSubmission_ReturnsForbidOutsideDevelopment()
        {
            var controller = CreateController(environmentName: Environments.Production);

            var result = await controller.SubmitMockSubmission(
                new MockApplicationGenerationResponse
                {
                    Provider = "workday",
                    JobId = "123",
                    FormId = "workday-123",
                    Locale = "en-US",
                    Submission = new ApplicationSubmitRequest
                    {
                        FormId = "workday-123",
                        JobId = "123"
                    }
                },
                CancellationToken.None);

            var objectResult = result.Result as ObjectResult;
            Assert.IsNotNull(objectResult);
            Assert.AreEqual(StatusCodes.Status403Forbidden, objectResult.StatusCode);
        }

        [TestMethod]
        public async Task GetRawMockSubmissionPayload_ReturnsForbidOutsideDevelopment()
        {
            var controller = CreateController(environmentName: Environments.Production);

            var result = await controller.GetRawMockSubmissionPayload(
                new MockApplicationGenerationResponse
                {
                    Provider = "workday",
                    JobId = "123",
                    FormId = "workday-123",
                    Locale = "en-US",
                    Submission = new ApplicationSubmitRequest
                    {
                        FormId = "workday-123",
                        JobId = "123"
                    }
                },
                CancellationToken.None);

            var objectResult = result as ObjectResult;
            Assert.IsNotNull(objectResult);
            Assert.AreEqual(StatusCodes.Status403Forbidden, objectResult.StatusCode);
        }

        [TestMethod]
        public async Task SubmitMockSubmission_SubmitsNestedPayloadInDevelopment()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var generator = new Mock<IApplicationMockSubmissionGenerator>(MockBehavior.Strict);
            var submissionService = new Mock<IApplicationSubmissionService>(MockBehavior.Strict);
            var submissionGroupProvider = new Mock<ISubmissionGroupProvider>(MockBehavior.Strict);
            var submission = new ApplicationSubmitRequest
            {
                FormId = "workday-123",
                JobId = "123",
                JobReference = "REF-123",
                Values =
                [
                    new ApplicationSubmissionValueDto
                    {
                        FieldId = "firstName",
                        Name = "firstName",
                        Value = "Test"
                    }
                ]
            };

            submissionGroupProvider
                .Setup(x => x.GetOrCreate(It.IsAny<HttpContext>()))
                .Returns("group-1");

            submissionService
                .Setup(x => x.SubmitAsync(submission, "en-US", "group-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationSubmitResponse
                {
                    Success = true,
                    SubmissionId = "sub-1",
                    CandidateId = "cand-1",
                    ApplicationId = "app-1",
                    CompletionHash = "hash-1",
                    Message = "ok"
                });

            var controller = CreateController(orchestrator, generator, submissionService, submissionGroupProvider);

            var result = await controller.SubmitMockSubmission(
                new MockApplicationGenerationResponse
                {
                    Provider = "workday",
                    JobId = "123",
                    FormId = "workday-123",
                    Locale = "en-US",
                    Submission = submission
                },
                CancellationToken.None);

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            var response = ok.Value as MockApplicationSubmitResponse;
            Assert.IsNotNull(response);
            Assert.IsTrue(response.Result.Success);
            Assert.AreEqual("sub-1", response.Result.SubmissionId);
            Assert.AreEqual("app-1", response.Result.ApplicationId);
            Assert.AreEqual("hash-1", response.Result.CompletionHash);
            Assert.AreEqual("123", response.Submission.JobId);
        }

        [TestMethod]
        public async Task SubmitMockSubmission_ReturnsFriendlyProblemDetailsForSubmissionException()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var generator = new Mock<IApplicationMockSubmissionGenerator>(MockBehavior.Strict);
            var submissionService = new Mock<IApplicationSubmissionService>(MockBehavior.Strict);
            var submissionGroupProvider = new Mock<ISubmissionGroupProvider>(MockBehavior.Strict);
            var submission = new ApplicationSubmitRequest
            {
                FormId = "workday-123",
                JobId = "123"
            };

            submissionGroupProvider
                .Setup(x => x.GetOrCreate(It.IsAny<HttpContext>()))
                .Returns("group-1");

            submissionService
                .Setup(x => x.SubmitAsync(submission, "en-US", "group-1", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    "The application contains invalid or unsupported values.",
                    new Dictionary<string, string[]>
                    {
                        ["submission"] = ["Enter a valid format for Phone Number"]
                    },
                    upstreamStatus: StatusCodes.Status500InternalServerError));

            var controller = CreateController(orchestrator, generator, submissionService, submissionGroupProvider);

            var result = await controller.SubmitMockSubmission(
                new MockApplicationGenerationResponse
                {
                    Provider = "workday",
                    JobId = "123",
                    FormId = "workday-123",
                    Locale = "en-US",
                    Submission = submission
                },
                CancellationToken.None);

            var objectResult = result.Result as ObjectResult;
            Assert.IsNotNull(objectResult);
            Assert.AreEqual(StatusCodes.Status400BadRequest, objectResult.StatusCode);

            var problem = objectResult.Value as ProblemDetails;
            Assert.IsNotNull(problem);
            Assert.AreEqual("Submission failed", problem.Title);
            Assert.AreEqual("InvalidRequest", problem.Extensions["code"]);
            Assert.AreEqual(StatusCodes.Status500InternalServerError, problem.Extensions["upstreamStatus"]);

            var errors = problem.Extensions["errors"] as IReadOnlyDictionary<string, string[]>;
            Assert.IsNotNull(errors);
            CollectionAssert.AreEqual(new[] { "Enter a valid format for Phone Number" }, errors["submission"]);
        }

        [TestMethod]
        public async Task GetRawMockSubmissionPayload_ReturnsRawPayloadInDevelopment()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var generator = new Mock<IApplicationMockSubmissionGenerator>(MockBehavior.Strict);
            var submission = new ApplicationSubmitRequest
            {
                FormId = "workday-123",
                JobId = "123",
                JobReference = "REF-123"
            };

            orchestrator
                .Setup(x => x.GenerateRawPayloadAsync(submission, "en-US", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationRawSubmitPayloadResponse
                {
                    RawPayload = "<Envelope />",
                    ContentType = "application/xml",
                    Format = "xml"
                });

            var controller = CreateController(orchestrator, generator);

            var result = await controller.GetRawMockSubmissionPayload(
                new MockApplicationGenerationResponse
                {
                    Provider = "workday",
                    JobId = "123",
                    FormId = "workday-123",
                    Locale = "en-US",
                    Submission = submission
                },
                CancellationToken.None);

            var content = result as ContentResult;
            Assert.IsNotNull(content);
            Assert.AreEqual("<Envelope />", content.Content);
            Assert.AreEqual("application/xml", content.ContentType);
        }

        [TestMethod]
        public async Task GetRawMockSubmissionPayload_ReturnsBadRequestWhenSubmissionMissing()
        {
            var controller = CreateController();

            var result = await controller.GetRawMockSubmissionPayload(
                new MockApplicationGenerationResponse
                {
                    Provider = "workday",
                    JobId = "123",
                    FormId = "workday-123",
                    Locale = "en-US",
                    Submission = null!
                },
                CancellationToken.None);

            var objectResult = result as ObjectResult;
            Assert.IsNotNull(objectResult);
            Assert.AreEqual(StatusCodes.Status400BadRequest, objectResult.StatusCode);
        }

        [TestMethod]
        public async Task GetRawMockSubmissionPayload_ReturnsFriendlyProblemDetailsForUnsupportedProvider()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var generator = new Mock<IApplicationMockSubmissionGenerator>(MockBehavior.Strict);
            var submission = new ApplicationSubmitRequest
            {
                FormId = "greenhouse-123",
                JobId = "123"
            };

            orchestrator
                .Setup(x => x.GenerateRawPayloadAsync(submission, "en-US", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new NotSupportedException("Raw payload generation is not supported by the configured provider."));

            var controller = CreateController(orchestrator, generator);

            var result = await controller.GetRawMockSubmissionPayload(
                new MockApplicationGenerationResponse
                {
                    Provider = "greenhouse",
                    JobId = "123",
                    FormId = "greenhouse-123",
                    Locale = "en-US",
                    Submission = submission
                },
                CancellationToken.None);

            var objectResult = result as ObjectResult;
            Assert.IsNotNull(objectResult);
            Assert.AreEqual(StatusCodes.Status501NotImplemented, objectResult.StatusCode);

            var problem = objectResult.Value as ProblemDetails;
            Assert.IsNotNull(problem);
            Assert.AreEqual("Capability unavailable", problem.Title);
        }

        private static MockApplicationApiController CreateController(
            Mock<IApplicationApiOrchestrator>? orchestrator = null,
            Mock<IApplicationMockSubmissionGenerator>? generator = null,
            Mock<IApplicationSubmissionService>? submissionService = null,
            Mock<ISubmissionGroupProvider>? submissionGroupProvider = null,
            string environmentName = "Development")
        {
            orchestrator ??= new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            generator ??= new Mock<IApplicationMockSubmissionGenerator>(MockBehavior.Strict);
            submissionService ??= new Mock<IApplicationSubmissionService>(MockBehavior.Strict);
            submissionGroupProvider ??= new Mock<ISubmissionGroupProvider>(MockBehavior.Strict);

            var environment = new Mock<IWebHostEnvironment>();
            environment.SetupGet(x => x.EnvironmentName).Returns(environmentName);

            return new MockApplicationApiController(
                orchestrator.Object,
                generator.Object,
                submissionService.Object,
                submissionGroupProvider.Object,
                environment.Object,
                NullLogger<MockApplicationApiController>.Instance)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }
    }
}
