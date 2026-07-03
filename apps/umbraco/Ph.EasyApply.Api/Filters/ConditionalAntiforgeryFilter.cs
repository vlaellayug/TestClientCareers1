using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;

namespace Ph.EasyApply.Api.Filters
{
    /// <summary>
    /// An asynchronous action filter that conditionally applies Antiforgery token validation.
    /// </summary>
    /// <remarks>
    /// This filter allows Antiforgery validation to be enabled or disabled at runtime
    /// based on the <see cref="ApplyConfig.RequireVerificationToken"/> setting.
    /// This is particularly useful in environments where Antiforgery might be handled
    /// by an upstream proxy or not required for specific testing scenarios,
    /// while still maintaining security for production environments.
    /// </remarks>
    public class ConditionalAntiforgeryFilter : IAsyncActionFilter
    {
        private readonly IAntiforgery antiforgery;
        private readonly ApplyConfig config;

        /// <summary>
        /// Initializes a new instance of the <see cref="ConditionalAntiforgeryFilter"/> class.
        /// </summary>
        /// <param name="antiforgery">The Antiforgery service used to validate tokens.</param>
        /// <param name="config">The application configuration, specifically for Antiforgery settings.</param>
        public ConditionalAntiforgeryFilter(IAntiforgery antiforgery, IOptions<ApplyConfig> config)
        {
            this.antiforgery = antiforgery;
            this.config = config.Value;
        }

        /// <summary>
        /// Called asynchronously before and after the action is executed.
        /// </summary>
        /// <param name="context">Context for the action currently being executed.</param>
        /// <param name="next">A delegate that, when executed, runs the next filter or the action itself.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Only attempt Antiforgery validation if the configuration explicitly requires it.
            if (config.RequireVerificationToken)
            {
                try
                {
                    // Validate the Antiforgery token present in the HTTP request.
                    // This typically checks for a token in the request headers or form fields.
                    await antiforgery.ValidateRequestAsync(context.HttpContext);
                }
                catch (AntiforgeryValidationException)
                {
                    // If validation fails, we set the Result to a ProblemDetails object.
                    // This "short-circuits" the request pipeline, preventing the controller action
                    // from executing and immediately returning an error response to the client.
                    context.Result = new ObjectResult(new ProblemDetails
                    {
                        Detail = "Your security session has expired. Please refresh the page and try again.",
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Session Expired"
                    });
                    return; // Stop further processing of the request pipeline.
                }
            }

            // If Antiforgery validation is not required by configuration OR validation passed successfully,
            // continue the request pipeline to the next filter or the controller action method.
            await next();
        }
    }
}