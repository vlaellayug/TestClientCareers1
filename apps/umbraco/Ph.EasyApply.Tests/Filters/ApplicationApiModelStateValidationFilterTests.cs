using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;
using Ph.EasyApply.Abstractions.Constants;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Controllers;
using Ph.EasyApply.Api.Filters;
using Ph.EasyApply.Api.Services;

namespace Ph.EasyApply.Tests.Filters
{
    [TestClass]
    public sealed class ApplicationApiModelStateValidationFilterTests
    {
        [TestMethod]
        public async Task OnActionExecutionAsync_ReturnsValidationProblemAndLogsInvalidSubmission()
        {
            var auditWriter = new Mock<IApplicationSubmissionAuditWriter>(MockBehavior.Strict);
            var submissionGroupProvider = new Mock<ISubmissionGroupProvider>(MockBehavior.Strict);

            submissionGroupProvider
                .Setup(x => x.GetOrCreate(It.IsAny<HttpContext>()))
                .Returns("group-1");

            auditWriter
                .Setup(x => x.LogFailureAsync(It.IsAny<string>(), "job-1", "REF-1", "en-GB", "group-1", "InvalidRequest", It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var filter = new ApplicationApiModelStateValidationFilter(auditWriter.Object, submissionGroupProvider.Object);
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Path = "/jobsapi/v1/application/submissions";
            httpContext.Request.Headers[HttpHeaderNames.AcceptLanguage] = "en-GB";

            var actionContext = new ActionContext(httpContext, new RouteData(), new ControllerActionDescriptor());
            var controller = new ApplicationSubmissionApiController(Mock.Of<IApplicationSubmissionService>(), submissionGroupProvider.Object, Mock.Of<Microsoft.AspNetCore.Antiforgery.IAntiforgery>());
            var filters = new List<IFilterMetadata>();
            var actionArguments = new Dictionary<string, object?>
            {
                ["request"] = new ApplicationSubmitRequest { JobId = "job-1", JobReference = "REF-1" }
            };
            var context = new ActionExecutingContext(actionContext, filters, actionArguments, controller);
            context.ModelState.AddModelError("request.Files[0].Base64", "The base64 payload is invalid.");

            await filter.OnActionExecutionAsync(
                context,
                () => Task.FromException<ActionExecutedContext>(new AssertFailedException("Should not execute action.")));

            var result = context.Result as BadRequestObjectResult;
            Assert.IsNotNull(result);
            var problem = result.Value as ValidationProblemDetails;
            Assert.IsNotNull(problem);
            Assert.AreEqual("InvalidRequest", problem.Extensions["code"]);
            Assert.IsTrue(problem.Errors.ContainsKey("files[0].base64"));
        }
    }
}
