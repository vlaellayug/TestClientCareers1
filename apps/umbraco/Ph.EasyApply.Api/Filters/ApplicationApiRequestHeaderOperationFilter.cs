using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Ph.EasyApply.Api;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Ph.EasyApply.Api.Filters
{
    /// <summary>
    /// Documents request headers used by the application API.
    /// </summary>
    public sealed class ApplicationApiRequestHeaderOperationFilter : IOperationFilter
    {
        /// <summary>
        /// Applies header documentation to matching endpoints.
        /// </summary>
        /// <param name="operation">The OpenAPI operation.</param>
        /// <param name="context">The operation filter context.</param>
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (!RequiresAntiforgeryHeader(context))
            {
                return;
            }

            operation.Parameters ??= [];

            if (operation.Parameters.Any(x => x.In == ParameterLocation.Header &&
                                              string.Equals(x.Name, ApplicationApiConstants.Header.RequestVerificationToken, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            operation.Parameters.Add(new OpenApiParameter
            {
                Name = ApplicationApiConstants.Header.RequestVerificationToken,
                In = ParameterLocation.Header,
                Required = false,
                Description = "Required when ApplyConfig.RequireVerificationToken is enabled.",
                Schema = new OpenApiSchema
                {
                    Type = "string"
                }
            });
        }

        private static bool RequiresAntiforgeryHeader(OperationFilterContext context)
        {
            if (context.MethodInfo.GetCustomAttributes(true).OfType<IgnoreAntiforgeryTokenAttribute>().Any())
            {
                return false;
            }

            if (context.MethodInfo.GetCustomAttributes(true).OfType<ServiceFilterAttribute>().Any(x => x.ServiceType == typeof(ConditionalAntiforgeryFilter)))
            {
                return true;
            }

            return context.MethodInfo.DeclaringType?.GetCustomAttributes(true)
                .OfType<ServiceFilterAttribute>()
                .Any(x => x.ServiceType == typeof(ConditionalAntiforgeryFilter)) == true;
        }
    }
}
