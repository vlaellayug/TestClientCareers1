using Asp.Versioning;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Attributes;
using Ph.EasyApply.Api.Models;
using Ph.EasyApply.Api.Services;
using Ph.EasyApply.Filters;
using Ph.EasyApply.GenericApi.Services;

namespace Ph.EasyApply.Api.Controllers
{
    /// <summary>
    /// Development-only helper endpoints for generating mock application payloads from live form definitions.
    /// </summary>
    [ApiVersion(ApplicationApiConstants.Version.V1)]
    [ApiExplorerSettings(GroupName = ApplicationApiConstants.RouteGroup.Application)]
    [VersionedApplicationApiRoute(ApplicationApiConstants.Path.Application + "/" + ApplicationApiConstants.Path.Dev)]
    [ApiController]
    [Produces("application/json")]
    public sealed class MockApplicationApiController : ControllerBase
    {
        private readonly IApplicationApiOrchestrator orchestrator;
        private readonly IApplicationMockSubmissionGenerator generator;
        private readonly IApplicationSubmissionService submissionService;
        private readonly ISubmissionGroupProvider submissionGroupProvider;
        private readonly IWebHostEnvironment environment;
        private readonly ILogger<MockApplicationApiController> logger;

        public MockApplicationApiController(IApplicationApiOrchestrator orchestrator, IApplicationMockSubmissionGenerator generator, IApplicationSubmissionService submissionService, ISubmissionGroupProvider submissionGroupProvider, IWebHostEnvironment environment, ILogger<MockApplicationApiController> logger)
        {
            this.orchestrator = orchestrator;
            this.generator = generator;
            this.submissionService = submissionService;
            this.submissionGroupProvider = submissionGroupProvider;
            this.environment = environment;
            this.logger = logger;
        }

        /// <summary>
        /// Generates a mock application submission payload for the supplied job.
        /// </summary>
        /// <remarks>
        /// This endpoint is intended for local development only and returns 403 outside development environments.
        /// It uses the live form contract and configured provider to generate a realistic submission payload for testing.
        /// </remarks>
        [HttpPost(ApplicationApiConstants.Path.MockSubmissions + "/{jobId}")]
        [ProducesResponseType(typeof(MockApplicationGenerationResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status501NotImplemented)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<MockApplicationGenerationResponse>> GenerateMockSubmission(
            [FromRoute] string jobId,
            [FromBody] MockApplicationGenerationRequest? request,
            CancellationToken ct)
        {
            if (environment.IsProduction())
            {
                return Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden", detail: "Not available in production.");
            }

            if (string.IsNullOrWhiteSpace(jobId))
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid job id", detail: "A job id is required.");
            }

            var fillMode = ParseFillMode(request?.FillMode);
            if (fillMode == null)
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid fill mode", detail: "fillMode must be either 'required' or 'all'.");
            }

            try
            {
                var form = await orchestrator.GetFormAsync(jobId, request?.LanguageCode, ct);
                var result = await generator.GenerateAsync(
                    form,
                    request?.LanguageCode,
                    fillMode.Value,
                    new MockApplicationSubmissionOverrides
                    {
                        CvBase64 = request?.CvBase64,
                        CvFileName = request?.CvFileName,
                        CvContentType = request?.CvContentType
                    },
                    ct);

                return Ok(new MockApplicationGenerationResponse
                {
                    Provider = result.Provider,
                    JobId = form.Job.JobId,
                    FormId = form.FormId,
                    Locale = result.Locale,
                    Warnings = result.Warnings,
                    Submission = result.Submission,
                    Summary = new MockApplicationGenerationSummaryDto
                    {
                        SectionCount = result.Summary.SectionCount,
                        RepeatableSectionCount = result.Summary.RepeatableSectionCount,
                        GeneratedValueCount = result.Summary.GeneratedValueCount,
                        GeneratedFileCount = result.Summary.GeneratedFileCount,
                        RequiredFieldCount = result.Summary.RequiredFieldCount,
                        GeneratedRequiredFieldCount = result.Summary.GeneratedRequiredFieldCount,
                        LookupSourcesUsed = result.Summary.LookupSourcesUsed,
                        GeneratedSectionIds = result.Summary.GeneratedSectionIds
                    }
                });
            }
            catch (Exception ex)
            {
                return HandleException(ex, $"generating mock application submission for job '{jobId}'");
            }
        }

        /// <summary>
        /// Submits a previously generated mock application payload using the nested submission object.
        /// </summary>
        /// <remarks>
        /// This endpoint is intended for local development only and returns 403 outside development environments.
        /// The request body should be the full response returned by the mock generation endpoint.
        /// </remarks>
        [HttpPost(ApplicationApiConstants.Path.MockSubmissions + "/submit")]
        [ProducesResponseType(typeof(MockApplicationSubmitResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status501NotImplemented)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<MockApplicationSubmitResponse>> SubmitMockSubmission(
            [FromBody] MockApplicationGenerationResponse request,
            CancellationToken ct)
        {
            if (environment.IsProduction())
            {
                return Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden", detail: "Not available in production.");
            }

            if (request?.Submission == null)
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request", detail: "A generated submission payload is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Submission.JobId))
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request", detail: "The nested submission.jobId is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Submission.FormId))
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request", detail: "The nested submission.formId is required.");
            }

            try
            {
                var submissionGroupId = submissionGroupProvider.GetOrCreate(HttpContext);
                var result = await submissionService.SubmitAsync(request.Submission, request.Locale, submissionGroupId, ct);

                return Ok(new MockApplicationSubmitResponse
                {
                    Provider = request.Provider,
                    JobId = request.JobId,
                    FormId = request.FormId,
                    Locale = request.Locale,
                    Submission = request.Submission,
                    Result = result
                });
            }
            catch (Exception ex)
            {
                return HandleException(ex, $"submitting mock application for job '{request.Submission.JobId}'");
            }
        }

        /// <summary>
        /// Generates the raw provider-specific payload for a previously generated mock application payload without submitting it.
        /// </summary>
        /// <remarks>
        /// This endpoint is intended for local development only and returns 403 outside development environments.
        /// The request body should be the full response returned by the mock generation endpoint.
        /// </remarks>
        [HttpPost(ApplicationApiConstants.Path.MockSubmissions + "/raw")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status501NotImplemented)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetRawMockSubmissionPayload(
            [FromBody] MockApplicationGenerationResponse request,
            CancellationToken ct)
        {
            if (environment.IsProduction())
            {
                return Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden", detail: "Not available in production.");
            }

            if (request?.Submission == null)
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request", detail: "A generated submission payload is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Submission.JobId))
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request", detail: "The nested submission.jobId is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Submission.FormId))
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request", detail: "The nested submission.formId is required.");
            }

            try
            {
                var result = await orchestrator.GenerateRawPayloadAsync(request.Submission, request.Locale, ct);

                return Content(result.RawPayload, result.ContentType);
            }
            catch (Exception ex)
            {
                return HandleException(ex, $"generating raw mock application payload for job '{request.Submission.JobId}'");
            }
        }

        private static MockApplicationFillMode? ParseFillMode(string? value)
        {
            return value?.Trim().ToLowerInvariant() switch
            {
                null or "" or "required" => MockApplicationFillMode.Required,
                "all" => MockApplicationFillMode.All,
                _ => null
            };
        }

        private ObjectResult HandleException(Exception ex, string operationDescription)
        {
            switch (ex)
            {
                case ApplicationSubmissionException submissionException:
                    logger.LogWarning(submissionException, "Submission failed while {OperationDescription}", operationDescription);
                    var instance = HttpContext?.Request.Path.Value ?? string.Empty;
                    var problem = ApplicationApiProblemDetailsFactory.CreateSubmissionProblemDetails(instance, submissionException);
                    return StatusCode(problem.Status ?? StatusCodes.Status500InternalServerError, problem);

                case KeyNotFoundException:
                    logger.LogWarning(ex, "Not found while {OperationDescription}", operationDescription);
                    return Problem(statusCode: StatusCodes.Status404NotFound, title: "Not found", detail: ex.Message);

                case NotSupportedException:
                    logger.LogWarning(ex, "Unsupported capability while {OperationDescription}", operationDescription);
                    return Problem(statusCode: StatusCodes.Status501NotImplemented, title: "Capability unavailable", detail: ex.Message);

                case InvalidOperationException:
                case ArgumentException:
                    logger.LogWarning(ex, "Invalid request while {OperationDescription}", operationDescription);
                    return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request", detail: ex.Message);

                default:
                    logger.LogError(ex, "Unexpected error while {OperationDescription}", operationDescription);
                    return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Internal Server Error", detail: $"An unexpected error occurred while {operationDescription}.");
            }
        }
    }
}
