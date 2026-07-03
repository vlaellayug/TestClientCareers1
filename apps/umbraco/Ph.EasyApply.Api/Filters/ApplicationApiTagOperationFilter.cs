using Microsoft.OpenApi.Models;
using Ph.EasyApply.Api.Controllers;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Ph.EasyApply.Api.Filters
{
    /// <summary>
    /// Assigns friendly Swagger tag headings to application API operations.
    /// </summary>
    public sealed class ApplicationApiTagOperationFilter : IOperationFilter
    {
        /// <summary>
        /// Applies controller-based tags to the generated operation.
        /// </summary>
        /// <param name="operation">The OpenAPI operation being generated.</param>
        /// <param name="context">The operation filter context.</param>
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var controllerType = context.MethodInfo.DeclaringType;
            if (controllerType == null)
            {
                return;
            }

            var tagName = controllerType == typeof(ApplicationFormApiController)
                || controllerType == typeof(ApplicationLookupApiController)
                || controllerType == typeof(ApplicationSubmissionApiController)
                ? "Application"
                : controllerType == typeof(CvParserApiController)
                    ? "CV Parsing"
                    : controllerType == typeof(MockApplicationApiController)
                        ? "Mock Submissions"
                        : controllerType == typeof(CrmCandidateApiController)
                            ? "CRM"
                        : null;

            if (tagName == null)
            {
                return;
            }

            operation.Tags =
            [
                new OpenApiTag
                {
                    Name = tagName
                }
            ];
        }
    }
}
