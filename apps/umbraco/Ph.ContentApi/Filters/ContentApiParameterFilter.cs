using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Ph.ContentApi.Filters;

public class ContentApiParameterFilter : IParameterFilter
{
    public void Apply(OpenApiParameter parameter, ParameterFilterContext context)
    {
        switch (parameter.Name)
        {
            case "fetch":
                AddQueryParameterDocumentation(parameter, FetchQueryParameterExamples(), "Specifies the content items to fetch. Refer to the documentation for more details on this.");
                break;
            case "filter":
                AddQueryParameterDocumentation(parameter, FilterQueryParameterExamples(), "Defines how to filter the fetched content items. Refer to the documentation for more details on this.");
                break;
            case "sort":
                AddQueryParameterDocumentation(parameter, SortQueryParameterExamples(), "Defines how to sort the found content items. Refer to the documentation for more details on this.");
                break;
            case "skip":
                parameter.Description = "Specifies the number of found content items to skip. Use this to control pagination of the response. Default value: 0";
                break;
            case "take":
                parameter.Description = "Specifies the number of found content items to take. Use this to control pagination of the response. Default value: 10";
                break;
            default:
                return;
        }
    }

    private static void AddQueryParameterDocumentation(OpenApiParameter parameter, Dictionary<string, OpenApiExample> examples, string description)
    {
        parameter.Description = description;
        parameter.Examples = examples;
    }

    private static Dictionary<string, OpenApiExample> FetchQueryParameterExamples() =>
        new()
        {
            { "Select all", new OpenApiExample { Value = new OpenApiString(string.Empty) } },
            {
                "Select all ancestors of a node by id",
                new OpenApiExample { Value = new OpenApiString("ancestors:id") }
            },
            {
                "Select all ancestors of a node by path",
                new OpenApiExample { Value = new OpenApiString("ancestors:path") }
            },
            {
                "Select all children of a node by id",
                new OpenApiExample { Value = new OpenApiString("children:id") }
            },
            {
                "Select all children of a node by path",
                new OpenApiExample { Value = new OpenApiString("children:path") }
            },
            {
                "Select all descendants of a node by id",
                new OpenApiExample { Value = new OpenApiString("descendants:id") }
            },
            {
                "Select all descendants of a node by path",
                new OpenApiExample { Value = new OpenApiString("descendants:path") }
            }
        };

    private static Dictionary<string, OpenApiExample> FilterQueryParameterExamples() =>
        new()
        {
            { "Default filter", new OpenApiExample { Value = new OpenApiString(string.Empty) } },
            {
                "Filter by content type (equals)",
                new OpenApiExample { Value = new OpenApiArray { new OpenApiString("contentType:alias1") } }
            },
            {
                "Filter by name (contains)",
                new OpenApiExample { Value = new OpenApiArray { new OpenApiString("name:nodeName") } }
            },
            //{
            //    "Filter by creation date (less than)",
            //    new OpenApiExample { Value = new OpenApiArray { new OpenApiString("createDate<2024-01-01") } }
            //},
            //{
            //    "Filter by update date (greater than or equal)",
            //    new OpenApiExample { Value = new OpenApiArray { new OpenApiString("updateDate>:2023-01-01") } }
            //}
        };

    private static Dictionary<string, OpenApiExample> SortQueryParameterExamples() =>
        new()
        {
            { "Default sort", new OpenApiExample { Value = new OpenApiString(string.Empty) } },
            {
                "Sort by create date",
                new OpenApiExample
                {
                    Value = new OpenApiArray
                    {
                        new OpenApiString("createDate:asc"), new OpenApiString("createDate:desc")
                    }
                }
            },
            //{
            //    "Sort by level",
            //    new OpenApiExample
            //    {
            //        Value = new OpenApiArray { new OpenApiString("level:asc"), new OpenApiString("level:desc") }
            //    }
            //},
            {
                "Sort by name",
                new OpenApiExample
                {
                    Value = new OpenApiArray { new OpenApiString("name:asc"), new OpenApiString("name:desc") }
                }
            },
            //{
            //    "Sort by sort order",
            //    new OpenApiExample
            //    {
            //        Value = new OpenApiArray
            //        {
            //            new OpenApiString("sortOrder:asc"), new OpenApiString("sortOrder:desc")
            //        }
            //    }
            //},
            //{
            //    "Sort by update date",
            //    new OpenApiExample
            //    {
            //        Value = new OpenApiArray
            //        {
            //            new OpenApiString("updateDate:asc"), new OpenApiString("updateDate:desc")
            //        }
            //    }
            //}
        };
}
