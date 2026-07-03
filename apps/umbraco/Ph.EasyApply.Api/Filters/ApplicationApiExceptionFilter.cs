using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Filters;

namespace Ph.EasyApply.Api.Filters
{
    /// <summary>
    /// Maps application API exceptions to stable HTTP problem responses.
    /// </summary>
    public sealed class ApplicationApiExceptionFilter : IAsyncExceptionFilter
    {
        private readonly ILogger<ApplicationApiExceptionFilter> logger;

        public ApplicationApiExceptionFilter(ILogger<ApplicationApiExceptionFilter> logger)
        {
            this.logger = logger;
        }

        public Task OnExceptionAsync(ExceptionContext context)
        {
            var instance = context.HttpContext.Request.Path.Value ?? string.Empty;

            switch (context.Exception)
            {
                case ApplicationJobNotFoundException ex:
                    logger.LogWarning(ex, "Application job not found");
                    context.Result = new ObjectResult(ApplicationApiProblemDetailsFactory.CreateJobNotFoundProblemDetails(instance, ex))
                    {
                        StatusCode = StatusCodes.Status404NotFound
                    };
                    context.ExceptionHandled = true;
                    break;

                case ApplicationSubmissionException ex:
                    logger.LogWarning(ex, "Submission failed with code {Code}", ex.Code);
                    context.Result = new ObjectResult(ApplicationApiProblemDetailsFactory.CreateSubmissionProblemDetails(instance, ex))
                    {
                        StatusCode = ApplicationApiProblemDetailsFactory.GetSubmissionStatusCode(ex.Code)
                    };
                    context.ExceptionHandled = true;
                    break;

                case KeyNotFoundException ex:
                    logger.LogWarning(ex, "Not found");
                    context.Result = new ObjectResult(ApplicationApiProblemDetailsFactory.CreateProblemDetails(instance, StatusCodes.Status404NotFound, "Not found", ex.Message))
                    {
                        StatusCode = StatusCodes.Status404NotFound
                    };
                    context.ExceptionHandled = true;
                    break;

                case NotSupportedException ex:
                    logger.LogWarning(ex, "Capability unavailable");
                    context.Result = new ObjectResult(ApplicationApiProblemDetailsFactory.CreateProblemDetails(instance, StatusCodes.Status501NotImplemented, "Capability unavailable", ex.Message))
                    {
                        StatusCode = StatusCodes.Status501NotImplemented
                    };
                    context.ExceptionHandled = true;
                    break;

                case ArgumentException:
                case InvalidOperationException:
                    logger.LogWarning(context.Exception, "Invalid request");
                    context.Result = new ObjectResult(ApplicationApiProblemDetailsFactory.CreateProblemDetails(instance, StatusCodes.Status400BadRequest, "Invalid request", context.Exception.Message))
                    {
                        StatusCode = StatusCodes.Status400BadRequest
                    };
                    context.ExceptionHandled = true;
                    break;

                default:
                    logger.LogError(context.Exception, "Unexpected application API error");
                    context.Result = new ObjectResult(ApplicationApiProblemDetailsFactory.CreateProblemDetails(instance, StatusCodes.Status500InternalServerError, "Internal Server Error", "An unexpected error occurred."))
                    {
                        StatusCode = StatusCodes.Status500InternalServerError
                    };
                    context.ExceptionHandled = true;
                    break;
            }

            return Task.CompletedTask;
        }

    }
}
