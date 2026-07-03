using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.EasyApply.Abstractions.Constants;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Attributes;
using Ph.EasyApply.Api.Filters;
using Ph.EasyApply.Api.Models;
using Ph.EasyApply.GenericApi.Services;

namespace Ph.EasyApply.Api.Controllers
{
    /// <summary>
    /// Handles generic application form retrieval and status endpoints.
    /// </summary>
    [ApiVersion(ApplicationApiConstants.Version.V1)]
    [ApiExplorerSettings(GroupName = ApplicationApiConstants.RouteGroup.Application)]
    [VersionedApplicationApiRoute(ApplicationApiConstants.Path.Application)]
    [ApiController]
    [Produces("application/json")]
    [ServiceFilter(typeof(ApplicationApiExceptionFilter))]
    [ServiceFilter(typeof(ApplicationApiModelStateValidationFilter))]
    public sealed class ApplicationFormApiController : ControllerBase
    {
        private readonly IApplicationApiOrchestrator orchestrator;

        public ApplicationFormApiController(IApplicationApiOrchestrator orchestrator)
        {
            this.orchestrator = orchestrator;
        }

        /// <summary>
        /// Returns the full generic form contract for the supplied job.
        /// </summary>
        /// <remarks>
        /// This response is safe for short-lived browser and shared-cache reuse.
        /// Cache variation includes the <c>Accept-Language</c> header so localized form variants do not overlap.
        /// The cache lifetime is intentionally short because job and application configuration can change.
        /// </remarks>
        [HttpGet(ApplicationApiConstants.Path.Forms + "/{jobId}")]
        [ResponseCache(Duration = 600, Location = ResponseCacheLocation.Any, VaryByHeader = HttpHeaderNames.AcceptLanguage)]
        [ServiceFilter(typeof(ConditionalAntiforgeryFilter))]
        [ProducesResponseType(typeof(ApplicationFormResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status501NotImplemented)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApplicationFormResponse>> GetForm(
            [FromRoute] ApplicationJobRoute route,
            [FromHeader(Name = HttpHeaderNames.AcceptLanguage)] string? languageCode,
            CancellationToken ct)
        {
            var response = await orchestrator.GetFormAsync(route.JobId, languageCode, ct);
            return Ok(response);
        }

        /// <summary>
        /// Checks whether the candidate has already applied for the supplied job.
        /// </summary>
        /// <remarks>
        /// Use this when the front end knows both a candidate identifier and a job identifier and wants to avoid
        /// presenting a duplicate application flow.
        /// </remarks>
        [HttpGet(ApplicationApiConstants.Path.Status)]
        [ServiceFilter(typeof(ConditionalAntiforgeryFilter))]
        [ProducesResponseType(typeof(ApplicationStatusResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status501NotImplemented)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApplicationStatusResponse>> Status(
            [FromQuery] ApplicationStatusQuery query,
            [FromHeader(Name = HttpHeaderNames.AcceptLanguage)] string? languageCode,
            CancellationToken ct)
        {
            var response = await orchestrator.GetStatusAsync(query.CandidateId, query.JobId, languageCode, ct);
            return Ok(response);
        }
    }
}
