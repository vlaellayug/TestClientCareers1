using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Controllers;
using Ph.EasyApply.Api.Models;
using Ph.EasyApply.Api.Services;
using Ph.EasyApply.GenericApi.Services;

namespace Ph.EasyApply.Tests.Controllers
{
    [TestClass]
    public sealed class ApplicationApiControllerTests
    {
        [TestMethod]
        public async Task GetForm_CallsOrchestratorAndReturnsOk()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.GetFormAsync("job-1", "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationFormResponse
                {
                    SuccessPageContent = new ApplicationSuccessPageDto
                    {
                        Id = Guid.Parse("7a6a86b7-61b8-476e-bc3b-76bd9cdee8bd"),
                        Name = "Completed",
                        ContentType = "applicationCompleted",
                        Route = new ApplicationSuccessPageRouteDto
                        {
                            Path = "/en/jobs/apply-workday/completed/"
                        }
                    }
                });

            var controller = new ApplicationFormApiController(orchestrator.Object);

            var result = await controller.GetForm(new ApplicationJobRoute { JobId = "job-1" }, "en-GB", CancellationToken.None);

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            Assert.IsInstanceOfType<ApplicationFormResponse>(ok.Value);
            var response = ok.Value as ApplicationFormResponse;
            Assert.IsNotNull(response);
            Assert.AreEqual("/en/jobs/apply-workday/completed/", response.SuccessPageContent?.Route?.Path);
        }

        [TestMethod]
        public async Task Status_CallsOrchestratorAndReturnsOk()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.GetStatusAsync("cand-1", "job-1", "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationStatusResponse());

            var controller = new ApplicationFormApiController(orchestrator.Object);

            var result = await controller.Status(new ApplicationStatusQuery { CandidateId = "cand-1", JobId = "job-1" }, "en-GB", CancellationToken.None);

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            Assert.IsInstanceOfType<ApplicationStatusResponse>(ok.Value);
        }

        [TestMethod]
        public async Task Lookup_CallsOrchestratorAndReturnsOk()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.ResolveLookupAsync("countries", It.IsAny<ApplicationLookupRequest>(), "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationLookupResponse());

            var controller = new ApplicationLookupApiController(orchestrator.Object);

            var result = await controller.Lookup(new ApplicationLookupRoute { SourceKey = "countries" }, new ApplicationLookupRequest(), "en-GB", CancellationToken.None);

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            Assert.IsInstanceOfType<ApplicationLookupResponse>(ok.Value);
        }

        [TestMethod]
        public async Task Validate_CallsOrchestratorAndReturnsOk()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            orchestrator
                .Setup(x => x.ValidateAsync("phone-number", It.IsAny<ApplicationValidationRequest>(), "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationValidationResponse());

            var controller = new ApplicationLookupApiController(orchestrator.Object);

            var result = await controller.Validate(new ApplicationValidationRoute { ValidatorKey = "phone-number" }, new ApplicationValidationRequest(), "en-GB", CancellationToken.None);

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            Assert.IsInstanceOfType<ApplicationValidationResponse>(ok.Value);
        }

        [TestMethod]
        public async Task Submit_UsesSubmissionGroupProviderAndReturnsOk()
        {
            var submissionService = new Mock<IApplicationSubmissionService>(MockBehavior.Strict);
            var submissionGroupProvider = new Mock<ISubmissionGroupProvider>(MockBehavior.Strict);
            var antiforgery = new Mock<IAntiforgery>(MockBehavior.Strict);

            submissionGroupProvider
                .Setup(x => x.GetOrCreate(It.IsAny<HttpContext>()))
                .Returns("group-1");

            submissionService
                .Setup(x => x.SubmitAsync(It.IsAny<ApplicationSubmitRequest>(), "en-GB", "group-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationSubmitResponse { Success = true });

            var controller = new ApplicationSubmissionApiController(submissionService.Object, submissionGroupProvider.Object, antiforgery.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };

            var result = await controller.Submit(new ApplicationSubmitRequest { JobId = "job-1", FormId = "form-1" }, "en-GB", CancellationToken.None);

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            Assert.IsInstanceOfType<ApplicationSubmitResponse>(ok.Value);
        }

        [TestMethod]
        public void GetAntiforgeryToken_ReturnsNamedResponse()
        {
            var submissionService = new Mock<IApplicationSubmissionService>(MockBehavior.Strict);
            var submissionGroupProvider = new Mock<ISubmissionGroupProvider>(MockBehavior.Strict);
            var antiforgery = new Mock<IAntiforgery>(MockBehavior.Strict);

            antiforgery
                .Setup(x => x.GetAndStoreTokens(It.IsAny<HttpContext>()))
                .Returns(new AntiforgeryTokenSet("request-token", "cookie-token", "form-field", "header-name"));

            var controller = new ApplicationSubmissionApiController(submissionService.Object, submissionGroupProvider.Object, antiforgery.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };

            var result = controller.GetAntiforgeryToken();

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            Assert.IsInstanceOfType<AntiforgeryTokenResponse>(ok.Value);
        }
    }
}
