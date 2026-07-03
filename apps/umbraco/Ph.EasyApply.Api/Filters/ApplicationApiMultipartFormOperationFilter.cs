using Microsoft.OpenApi.Models;
using Ph.EasyApply.Api.Controllers;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Ph.EasyApply.Api.Filters
{
    /// <summary>
    /// Normalizes multipart form upload documentation for the application API CV parsing endpoint.
    /// </summary>
    public sealed class ApplicationApiMultipartFormOperationFilter : IOperationFilter
    {
        /// <summary>
        /// Applies multipart request body metadata to the CV upload endpoint.
        /// </summary>
        /// <param name="operation">The OpenAPI operation being generated.</param>
        /// <param name="context">The operation filter context.</param>
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (context.MethodInfo.DeclaringType != typeof(CvParserApiController) ||
                !string.Equals(context.MethodInfo.Name, nameof(CvParserApiController.ParseCv), StringComparison.Ordinal))
            {
                return;
            }

            operation.RequestBody = new OpenApiRequestBody
            {
                Required = true,
                Content =
                {
                    ["multipart/form-data"] = new OpenApiMediaType
                    {
                        Schema = new OpenApiSchema
                        {
                            Type = "object",
                            Required = new HashSet<string> { "file" },
                            Properties = new Dictionary<string, OpenApiSchema>
                            {
                                ["file"] = new()
                                {
                                    Type = "string",
                                    Format = "binary",
                                    Description = "CV file to parse."
                                }
                            }
                        }
                    }
                }
            };
        }
    }
}
