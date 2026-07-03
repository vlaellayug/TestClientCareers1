using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Filters;

namespace Ph.EasyApply.Tests.Filters
{
    [TestClass]
    public sealed class ApplicationApiExceptionFilterTests
    {
        [TestMethod]
        public async Task OnExceptionAsync_MapsSubmissionExceptionToProblemDetails()
        {
            var filter = new ApplicationApiExceptionFilter(NullLogger<ApplicationApiExceptionFilter>.Instance);
            var context = CreateContext(new ApplicationSubmissionException(ApplicationSubmissionErrorCode.UpstreamSubmitFailed, "Upstream failed.", upstreamStatus: 503));

            await filter.OnExceptionAsync(context);

            var result = context.Result as ObjectResult;
            Assert.IsNotNull(result);
            Assert.AreEqual(StatusCodes.Status502BadGateway, result.StatusCode);
            var problem = result.Value as ProblemDetails;
            Assert.IsNotNull(problem);
            Assert.AreEqual("UpstreamSubmitFailed", problem.Extensions["code"]);
            Assert.AreEqual(503, problem.Extensions["upstreamStatus"]);
        }

        [TestMethod]
        public async Task OnExceptionAsync_MapsInvalidOperationToBadRequest()
        {
            var filter = new ApplicationApiExceptionFilter(NullLogger<ApplicationApiExceptionFilter>.Instance);
            var context = CreateContext(new InvalidOperationException("Bad request."));

            await filter.OnExceptionAsync(context);

            var result = context.Result as ObjectResult;
            Assert.IsNotNull(result);
            Assert.AreEqual(StatusCodes.Status400BadRequest, result.StatusCode);
        }

        [TestMethod]
        public async Task OnExceptionAsync_MapsApplicationJobNotFoundToNotFoundWithContent()
        {
            var filter = new ApplicationApiExceptionFilter(NullLogger<ApplicationApiExceptionFilter>.Instance);
            var context = CreateContext(new ApplicationJobNotFoundException(
                "Job missing.",
                new ApplicationJobNotFoundDto
                {
                    Heading = "Job Not Found",
                    MessageHtml = "<p>This job is no longer available.</p>"
                }));

            await filter.OnExceptionAsync(context);

            var result = context.Result as ObjectResult;
            Assert.IsNotNull(result);
            Assert.AreEqual(StatusCodes.Status404NotFound, result.StatusCode);
            var problem = result.Value as ProblemDetails;
            Assert.IsNotNull(problem);
            Assert.IsTrue(problem.Extensions.TryGetValue("jobNotFoundContent", out var extension));
            var content = extension as ApplicationJobNotFoundDto;
            Assert.IsNotNull(content);
            Assert.AreEqual("Job Not Found", content.Heading);
            Assert.AreEqual("<p>This job is no longer available.</p>", content.MessageHtml);
        }

        [TestMethod]
        public async Task OnExceptionAsync_MapsUnexpectedExceptionToInternalServerError()
        {
            var filter = new ApplicationApiExceptionFilter(NullLogger<ApplicationApiExceptionFilter>.Instance);
            var context = CreateContext(new Exception("Boom"));

            await filter.OnExceptionAsync(context);

            var result = context.Result as ObjectResult;
            Assert.IsNotNull(result);
            Assert.AreEqual(StatusCodes.Status500InternalServerError, result.StatusCode);
        }

        private static ExceptionContext CreateContext(Exception exception)
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Path = "/jobsapi/v1/application/submissions";

            return new ExceptionContext(
                new ActionContext(httpContext, new RouteData(), new ActionDescriptor()),
                [])
            {
                Exception = exception
            };
        }
    }
}
