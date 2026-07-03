using Asp.Versioning;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Ph.EasyApply.Api.Filters;

namespace Ph.EasyApply.Api.Configuration
{
    /// <summary>
    /// Swagger configuration for the application API.
    /// </summary>
    public static class ApplicationApiSwaggerConfiguration
    {
        /// <summary>
        /// Adds Swagger metadata for the versioned application API.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <returns>The updated service collection.</returns>
        public static IServiceCollection AddHdApplicationApiSwagger(this IServiceCollection services)
        {
            services.AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1, 0);
                options.AssumeDefaultVersionWhenUnspecified = false;
                options.ReportApiVersions = true;
                options.ApiVersionReader = new UrlSegmentApiVersionReader();
            }).AddApiExplorer(options =>
            {
                options.GroupNameFormat = "'v'VVV";
                options.SubstituteApiVersionInUrl = true;
            });

            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc(ApplicationApiConstants.Swagger.ApiName, new OpenApiInfo
                {
                    Title = ApplicationApiConstants.Swagger.Title,
                    Version = ApplicationApiConstants.Version.V1,
                    Description = ApplicationApiConstants.Swagger.Description
                });

                options.TagActionsBy(api =>
                {
                    var controllerName = api.ActionDescriptor.RouteValues["controller"];

                    return controllerName switch
                    {
                        "ApplicationFormApi" => ["Application"],
                        "ApplicationLookupApi" => ["Application"],
                        "ApplicationSubmissionApi" => ["Application"],
                        "GenericCvParserApi" => ["CV Parsing"],
                        "MockApplicationApi" => ["Mock Submissions"],
                        "CrmCandidateApi" => ["CRM"],
                        _ when api.GroupName != null => [api.GroupName],
                        _ => [controllerName ?? "Unknown"]
                    };
                });

                options.OperationFilter<ApplicationApiRequestHeaderOperationFilter>();
                options.OperationFilter<ApplicationApiMultipartFormOperationFilter>();
                options.OperationFilter<ApplicationApiTagOperationFilter>();
                options.DocumentFilter<ApplicationApiTagDocumentFilter>();
            });

            return services;
        }
    }
}
