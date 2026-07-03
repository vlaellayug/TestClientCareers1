using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Ph.EasyApply.Abstractions.Constants;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Controllers;
using Ph.EasyApply.Api.Services;
using Ph.EasyApply.Filters;

namespace Ph.EasyApply.Api.Filters
{
    /// <summary>
    /// Short-circuits invalid application API requests with a stable validation problem contract.
    /// </summary>
    public sealed class ApplicationApiModelStateValidationFilter : IAsyncActionFilter, IOrderedFilter
    {
        private readonly IApplicationSubmissionAuditWriter auditWriter;
        private readonly ISubmissionGroupProvider submissionGroupProvider;

        public ApplicationApiModelStateValidationFilter(
            IApplicationSubmissionAuditWriter auditWriter,
            ISubmissionGroupProvider submissionGroupProvider)
        {
            this.auditWriter = auditWriter;
            this.submissionGroupProvider = submissionGroupProvider;
        }

        public int Order => int.MinValue;

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (context.ModelState.IsValid)
            {
                await next();
                return;
            }

            if (context.Controller is ApplicationSubmissionApiController)
            {
                var request = context.ActionArguments.Values.OfType<ApplicationSubmitRequest>().FirstOrDefault();
                var submissionGroupId = submissionGroupProvider.GetOrCreate(context.HttpContext);
                var applicationId = Guid.NewGuid().ToString("N");
                var languageCode = context.HttpContext.Request.Headers[HttpHeaderNames.AcceptLanguage].FirstOrDefault();
                var normalizedLanguageCode = string.IsNullOrWhiteSpace(languageCode) ? "default" : languageCode;

                await auditWriter.LogFailureAsync(
                    applicationId,
                    request?.JobId,
                    request?.JobReference,
                    normalizedLanguageCode,
                    submissionGroupId,
                    ApplicationSubmissionErrorCode.InvalidRequest.ToString(),
                    "The application payload is missing required fields or contains invalid data.",
                    null,
                    context.HttpContext.RequestAborted);
            }

            var problem = ApplicationApiProblemDetailsFactory.CreateValidationProblemDetails(
                context.HttpContext.Request.Path.Value ?? string.Empty,
                context.ModelState);

            context.Result = new BadRequestObjectResult(problem);
        }
    }
}
