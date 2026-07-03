using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Ph.BasePackage.Configuration;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Controllers;
using Ph.ContentApi.Controllers;
using Ph.ContentApi.Filters;

namespace Ph.ContentApi.Configuration
{
    /// <summary>
    /// Configuration for the HD Content API Swagger documentation
    /// </summary>
    public static class ContentApiSwaggerConfiguration
    {
        /// <summary>
        /// Configures Swagger for the custom Delivery API
        /// </summary>
        public static IServiceCollection AddHdContentApiSwagger(this IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc(ContentApiConfig.ApiName, new OpenApiInfo
                {
                    Title = "HD Delivery API",
                    Version = ApiConstants.Version.V1,
                    Description = "Custom Delivery API for content, navigation, search, and translations"
                });

                // Apply filters
                options.ParameterFilter<ContentApiParameterFilter>();

                // Group API endpoints by controller area
                options.TagActionsBy(api =>
                {
                    if (api.GroupName != null)
                    {
                        return [api.GroupName];
                    }

                    var controllerName = api.ActionDescriptor.RouteValues["controller"];
                    return [controllerName ?? "Unknown"];
                });

                // Enable XML documentation if available
                var xmlFiles = Directory.GetFiles(AppContext.BaseDirectory, "*.xml");
                foreach (var xmlFile in xmlFiles)
                {
                    options.IncludeXmlComments(xmlFile);
                }


                // Add document filter to directly add Block schemas
                options.DocumentFilter<BlockTypesDocumentFilter>();

                // Configure security definitions if needed
                options.AddSecurityDefinition(ApiConstants.Header.ApiKey, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Header,
                    Name = ApiConstants.Header.ApiKey,
                    Description = "API Key for accessing protected endpoints"
                });

                // Add security requirement to apply the API key to all endpoints
                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = ApiConstants.Header.ApiKey
                            }
                        },
                        Array.Empty<string>()
                    }
                });

                // Configure versioning - include all ContentApi controllers
                options.DocInclusionPredicate((docName, api) =>
                {
                    if (api.ActionDescriptor is Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor controllerActionDescriptor)
                    {
                        var controllerType = controllerActionDescriptor.ControllerTypeInfo;

                        if (docName == ContentApiConfig.ApiName)
                        {
                            return controllerType.IsSubclassOf(typeof(ApiControllerBase)) || controllerType.IsSubclassOf(typeof(ContentApiControllerBase));
                        }

                        if (docName == "jobsapi")
                        {
                            return string.Equals(api.GroupName, "Application", StringComparison.Ordinal);
                        }
                    }

                    return false;
                });
            });

            return services;
        }
    }
}
