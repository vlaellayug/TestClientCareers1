using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Ph.ContentApi.Filters;

/// <summary>
/// Documents the raw JSON request body used by the SubmitApplication action.
/// </summary>
public sealed class SubmitApplicationOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (!IsSubmitApplicationAction(context))
        {
            return;
        }

        operation.RequestBody = new OpenApiRequestBody
        {
            Required = true,
            Description = "Candidate application JSON payload submitted in the request body. This action reads raw JSON from the body and combines it with the query string values.",
            Content =
            {
                ["application/json"] = new OpenApiMediaType
                {
                    Schema = CreateRequestSchema(),
                    Example = CreateRequestExample()
                }
            }
        };
    }

    private static bool IsSubmitApplicationAction(OperationFilterContext context)
    {
        if (context.ApiDescription.ActionDescriptor is not ControllerActionDescriptor actionDescriptor)
        {
            return false;
        }

        return string.Equals(actionDescriptor.ControllerTypeInfo.FullName, "Ph.EasyApply.Controllers.ApplicationSubmissionApiController", StringComparison.Ordinal)
            && string.Equals(actionDescriptor.MethodInfo.Name, "Submit", StringComparison.Ordinal);
    }

    private static OpenApiSchema CreateRequestSchema()
    {
        return new OpenApiSchema
        {
            Type = "object",
            Description = "Workday-style candidate application payload.",
            Required = new HashSet<string> { "candidate", "gdpr_consent", "job_id" },
            Properties = new Dictionary<string, OpenApiSchema>
            {
                ["candidate"] = new()
                {
                    Type = "object",
                    Required = new HashSet<string> { "first_name", "last_name", "email_address" },
                    Properties = new Dictionary<string, OpenApiSchema>
                    {
                        ["candidateId"] = new() { Type = "string", Description = "Existing Workday candidate reference when available." },
                        ["first_name"] = new() { Type = "string" },
                        ["last_name"] = new() { Type = "string" },
                        ["email_address"] = new() { Type = "string", Format = "email" },
                        ["phone_number"] = new() { Type = "string" },
                        ["phone_type"] = new() { Type = "string", Description = "Workday WID reference." },
                        ["phone_code"] = new() { Type = "string", Description = "Workday country phone code reference." },
                        ["location"] = new()
                        {
                            Type = "object",
                            Properties = new Dictionary<string, OpenApiSchema>
                            {
                                ["city"] = new() { Type = "string" },
                                ["country"] = new() { Type = "string" },
                                ["post_code"] = new() { Type = "string" },
                                ["region_code"] = new() { Type = "string" }
                            }
                        },
                        ["social_links"] = new()
                        {
                            Type = "array",
                            Items = new OpenApiSchema
                            {
                                Type = "object",
                                Properties = new Dictionary<string, OpenApiSchema>
                                {
                                    ["url"] = new() { Type = "string", Format = "uri" }
                                }
                            }
                        },
                        ["work_experience"] = new()
                        {
                            Type = "array",
                            Items = new OpenApiSchema
                            {
                                Type = "object",
                                Properties = new Dictionary<string, OpenApiSchema>
                                {
                                    ["job_title"] = new() { Type = "string" },
                                    ["company"] = new() { Type = "string" },
                                    ["location"] = new() { Type = "string" },
                                    ["current"] = new() { Type = "boolean" },
                                    ["from"] = new() { Type = "string" },
                                    ["to"] = new() { Type = "string" },
                                    ["description"] = new() { Type = "string" }
                                }
                            }
                        },
                        ["education_experience"] = new()
                        {
                            Type = "array",
                            Items = new OpenApiSchema
                            {
                                Type = "object",
                                Properties = new Dictionary<string, OpenApiSchema>
                                {
                                    ["school_name"] = new() { Type = "string" },
                                    ["degree"] = new() { Type = "string" },
                                    ["field_of_study"] = new() { Type = "string" },
                                    ["grade_average"] = new() { Type = "string" }
                                }
                            }
                        },
                        ["language_skills"] = new()
                        {
                            Type = "array",
                            Items = new OpenApiSchema
                            {
                                Type = "object",
                                Properties = new Dictionary<string, OpenApiSchema>
                                {
                                    ["spoken"] = new() { Type = "string" },
                                    ["fluent"] = new() { Type = "boolean" },
                                    ["proficiency"] = new() { Type = "string" }
                                }
                            }
                        },
                        ["gender"] = new() { Type = "string" },
                        ["veteran_status"] = new() { Type = "string" },
                        ["ethnicity"] = new() { Type = "string" },
                        ["availability_date"] = new() { Type = "string", Nullable = true },
                        ["skills"] = new() { Type = "array", Items = new OpenApiSchema { Type = "string" } },
                        ["applicant_source"] = new() { Type = "string" }
                    }
                },
                ["attachments"] = new()
                {
                    Type = "array",
                    Items = new OpenApiSchema
                    {
                        Type = "object",
                        Required = new HashSet<string> { "name", "data", "type" },
                        Properties = new Dictionary<string, OpenApiSchema>
                        {
                            ["name"] = new() { Type = "string" },
                            ["data"] = new() { Type = "string", Description = "Base64-encoded file contents." },
                            ["type"] = new() { Type = "string", Description = "Attachment type such as CV." },
                            ["content_type"] = new() { Type = "string" }
                        }
                    }
                },
                ["screening_questionnaires"] = new()
                {
                    Type = "array",
                    Items = new OpenApiSchema
                    {
                        Type = "object",
                        Properties = new Dictionary<string, OpenApiSchema>
                        {
                            ["questionnaire_id"] = new() { Type = "string" },
                            ["answers"] = new()
                            {
                                Type = "array",
                                Items = new OpenApiSchema
                                {
                                    Type = "object",
                                    Properties = new Dictionary<string, OpenApiSchema>
                                    {
                                        ["question_id"] = new() { Type = "string" },
                                        ["type"] = new() { Type = "string" },
                                        ["order"] = new() { Type = "string" },
                                        ["answer"] = new()
                                        {
                                            OneOf =
                                            [
                                                new OpenApiSchema { Type = "string" },
                                                new OpenApiSchema { Type = "number" },
                                                new OpenApiSchema { Type = "boolean" },
                                                new OpenApiSchema { Type = "array", Items = new OpenApiSchema { Type = "string" } }
                                            ]
                                        }
                                    }
                                }
                            }
                        }
                    }
                },
                ["gdpr_consent"] = new()
                {
                    Type = "object",
                    Properties = new Dictionary<string, OpenApiSchema>
                    {
                        ["given"] = new() { Type = "boolean" }
                    }
                },
                ["job_id"] = new() { Type = "string" },
                ["resume_content"] = new() { Type = "string", Description = "Base64-encoded resume content." },
                ["resume_content_filename"] = new() { Type = "string" },
                ["resume_content_mimetype"] = new() { Type = "string" },
                ["recruiting_stage"] = new() { Type = "string" }
            }
        };
    }

    private static OpenApiObject CreateRequestExample() =>
        new()
        {
            ["attachments"] = new OpenApiArray
            {
                new OpenApiObject
                {
                    ["content_type"] = new OpenApiString("application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
                    ["data"] = new OpenApiString("UEsDBBAAAAAA=="),
                    ["name"] = new OpenApiString("Example_CV4.docx"),
                    ["type"] = new OpenApiString("Resume")
                }
            },
            ["candidate"] = new OpenApiObject
            {
                ["availability_date"] = new OpenApiNull(),
                ["candidateId"] = new OpenApiString("c8abeb73c4519002df628ea90e210000"),
                ["education_experience"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["degree"] = new OpenApiString("514bb18f9ff501a4017a9797b14e792b"),
                        ["field_of_study"] = new OpenApiString("514bb18f9ff501a360394d9ab24ea92b"),
                        ["grade_average"] = new OpenApiString("2.i"),
                        ["school_name"] = new OpenApiString("University of California, Irvine")
                    }
                },
                ["email_address"] = new OpenApiString("karen.doe@happydance.love"),
                ["ethnicity"] = new OpenApiNull(),
                ["first_name"] = new OpenApiString("Karen"),
                ["gender"] = new OpenApiNull(),
                ["language_skills"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["fluent"] = new OpenApiBoolean(true),
                        ["proficiency"] = new OpenApiString("514bb18f9ff5013ca88999b1b24ef12c"),
                        ["spoken"] = new OpenApiString("514bb18f9ff501c08512d2b9b24e082d")
                    }
                },
                ["last_name"] = new OpenApiString("Doe"),
                ["location"] = new OpenApiObject
                {
                    ["city"] = new OpenApiString("Santa Monica"),
                    ["country"] = new OpenApiString("USA"),
                    ["post_code"] = new OpenApiString("90401"),
                    ["region_code"] = new OpenApiString("CA")
                },
                ["phone_code"] = new OpenApiString("db8d3ca6446c11de98360015c5e6daf6"),
                ["phone_number"] = new OpenApiString("2345678901"),
                ["phone_type"] = new OpenApiString("514bb18f9ff5014b540171eba24e2b03"),
                ["skills"] = new OpenApiArray
                {
                    new OpenApiString(".NET"),
                    new OpenApiString("C#"),
                    new OpenApiString("ASP.NET MVC"),
                    new OpenApiString("TypeScript"),
                    new OpenApiString("JavaScript"),
                    new OpenApiString("SQL"),
                    new OpenApiString("Oracle")
                },
                ["social_links"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["url"] = new OpenApiString("https://www.linkedin.com/in/karen.doe")
                    }
                },
                ["veteran_status"] = new OpenApiNull(),
                ["work_experience"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["company"] = new OpenApiString("OpenTek"),
                        ["current"] = new OpenApiBoolean(true),
                        ["description"] = new OpenApiString("Led architecture and development"),
                        ["from"] = new OpenApiString("2022-06-01"),
                        ["job_title"] = new OpenApiString("Senior .NET Developer"),
                        ["location"] = new OpenApiString("San Francisco, CA"),
                        ["to"] = new OpenApiNull()
                    },
                    new OpenApiObject
                    {
                        ["company"] = new OpenApiString("NXT Systems"),
                        ["current"] = new OpenApiBoolean(false),
                        ["description"] = new OpenApiString("Developed core features for SaaS platform"),
                        ["from"] = new OpenApiString("2019-08-01"),
                        ["job_title"] = new OpenApiString("Software Engineer"),
                        ["location"] = new OpenApiString("Palo Alto, CA"),
                        ["to"] = new OpenApiString("2022-05-01")
                    }
                }
            },
            ["gdpr_consent"] = new OpenApiObject
            {
                ["given"] = new OpenApiBoolean(true)
            },
            ["job_id"] = new OpenApiString("r0020795"),
            ["resume_content"] = new OpenApiString("UEsDBB....."),
            ["resume_content_filename"] = new OpenApiString("Example_CV4.docx"),
            ["resume_content_mimetype"] = new OpenApiString("application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
            ["screening_questionnaires"] = new OpenApiArray
            {
                new OpenApiObject
                {
                    ["questionnaire_id"] = new OpenApiString("d9041db9e0141000b69c0f9df43d0000"),
                    ["answers"] = new OpenApiArray
                    {
                        new OpenApiObject
                        {
                            ["answer"] = new OpenApiString("4c7ddf3c7d791001ed4b068c7ef00000"),
                            ["order"] = new OpenApiString("a"),
                            ["question_id"] = new OpenApiString("d9041db9e0141000b69c1037b17b0000"),
                            ["type"] = new OpenApiString("MULTIPLE_CHOICE_SINGLE_SELECT")
                        },
                        new OpenApiObject
                        {
                            ["answer"] = new OpenApiString("12 weeks"),
                            ["order"] = new OpenApiString("g"),
                            ["question_id"] = new OpenApiString("d9041db9e0141000b69c133927ab0002"),
                            ["type"] = new OpenApiString("TEXT")
                        },
                        new OpenApiObject
                        {
                            ["answer"] = new OpenApiInteger(40000),
                            ["order"] = new OpenApiString("i"),
                            ["question_id"] = new OpenApiString("d9041db9e0141000b69c1506b2df0000"),
                            ["type"] = new OpenApiString("NUMERIC")
                        }
                    }
                }
            }
        };
}
