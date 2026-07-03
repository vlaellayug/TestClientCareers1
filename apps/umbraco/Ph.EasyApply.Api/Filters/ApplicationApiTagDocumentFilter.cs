using Microsoft.OpenApi.Models;
using Ph.EasyApply.Api;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Ph.EasyApply.Api.Filters
{
    /// <summary>
    /// Adds friendly tag metadata to the application API Swagger document.
    /// </summary>
    public sealed class ApplicationApiTagDocumentFilter : IDocumentFilter
    {
        /// <summary>
        /// Applies tag metadata to the generated document.
        /// </summary>
        /// <param name="swaggerDoc">The generated Swagger document.</param>
        /// <param name="context">The document filter context.</param>
        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            if (!string.Equals(context.DocumentName, ApplicationApiConstants.Swagger.ApiName, StringComparison.Ordinal))
            {
                return;
            }

            swaggerDoc.Tags =
            [
                new OpenApiTag
                {
                    Name = "Application",
                    Description = "Generic application form retrieval, lookups, validation, status, submissions, and antiforgery endpoints."
                },
                new OpenApiTag
                {
                    Name = "CV Parsing",
                    Description = "Endpoints for parsing uploaded or base64-encoded CV payloads into normalized candidate data."
                },
                new OpenApiTag
                {
                    Name = "Mock Submissions",
                    Description = "Development-only endpoints for generating and submitting mock application payloads."
                },
                new OpenApiTag
                {
                    Name = "CRM",
                    Description = "Endpoints for sending candidate data from the application flow to the configured CRM integration."
                }
            ];
        }
    }
}
