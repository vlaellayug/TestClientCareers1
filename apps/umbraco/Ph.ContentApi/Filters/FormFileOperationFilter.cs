using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Ph.ContentApi.Filters;

/// <summary>
/// Adds explicit multipart/form-data request bodies for actions that accept uploaded files.
/// </summary>
public sealed class FormFileOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var formParameters = context.ApiDescription.ParameterDescriptions
            .Where(IsFormParameter)
            .ToList();

        if (formParameters.Count == 0)
        {
            return;
        }

        var schema = new OpenApiSchema
        {
            Type = "object",
            Properties = new Dictionary<string, OpenApiSchema>(),
            Required = new HashSet<string>()
        };

        foreach (var parameter in formParameters)
        {
            var parameterType = GetParameterType(parameter);
            if (parameterType is null)
            {
                continue;
            }

            schema.Properties[parameter.Name] = CreateSchema(parameterType, context);

            if (parameter.IsRequired)
            {
                schema.Required.Add(parameter.Name);
            }
        }

        if (schema.Required.Count == 0)
        {
            schema.Required = null;
        }

        operation.Parameters = operation.Parameters
            .Where(parameter => formParameters.All(formParameter => !string.Equals(formParameter.Name, parameter.Name, StringComparison.Ordinal)))
            .ToList();

        operation.RequestBody = new OpenApiRequestBody
        {
            Required = formParameters.Any(parameter => parameter.IsRequired),
            Content =
            {
                ["multipart/form-data"] = new OpenApiMediaType
                {
                    Schema = schema
                }
            }
        };
    }

    private static bool IsFormParameter(ApiParameterDescription parameter)
    {
        if (parameter.Source?.Id == "FormFile")
        {
            return true;
        }

        if (parameter.Source?.Id != "Form")
        {
            return false;
        }

        var parameterType = GetParameterType(parameter);
        return parameterType != null;
    }

    private static Type? GetParameterType(ApiParameterDescription parameter) =>
        (parameter.ParameterDescriptor as ControllerParameterDescriptor)?.ParameterInfo.ParameterType;

    private static OpenApiSchema CreateSchema(Type parameterType, OperationFilterContext context)
    {
        if (typeof(IFormFile).IsAssignableFrom(parameterType))
        {
            return new OpenApiSchema
            {
                Type = "string",
                Format = "binary"
            };
        }

        if (typeof(IEnumerable<IFormFile>).IsAssignableFrom(parameterType))
        {
            return new OpenApiSchema
            {
                Type = "array",
                Items = new OpenApiSchema
                {
                    Type = "string",
                    Format = "binary"
                }
            };
        }

        return context.SchemaGenerator.GenerateSchema(parameterType, context.SchemaRepository);
    }
}
