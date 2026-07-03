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
    /// Handles generic application lookups and server-side validation endpoints.
    /// </summary>
    [ApiVersion(ApplicationApiConstants.Version.V1)]
    [ApiExplorerSettings(GroupName = ApplicationApiConstants.RouteGroup.Application)]
    [VersionedApplicationApiRoute(ApplicationApiConstants.Path.Application)]
    [ApiController]
    [Produces("application/json")]
    [ServiceFilter(typeof(ApplicationApiExceptionFilter))]
    [ServiceFilter(typeof(ApplicationApiModelStateValidationFilter))]
    public sealed class ApplicationLookupApiController : ControllerBase
    {
        private readonly IApplicationApiOrchestrator orchestrator;

        public ApplicationLookupApiController(IApplicationApiOrchestrator orchestrator)
        {
            this.orchestrator = orchestrator;
        }

        /// <summary>
        /// Resolves a configured lookup source for a form field such as regions, schools, or countries.
        /// </summary>
        /// <remarks>
        /// Use the <c>sourceKey</c> from the form contract's <c>dataSources</c> collection. When antiforgery is enabled,
        /// include the <c>RequestVerificationToken</c> header returned by the antiforgery endpoint.
        /// </remarks>
        [HttpPost(ApplicationApiConstants.Path.Lookups + "/{sourceKey}")]
        [ServiceFilter(typeof(ConditionalAntiforgeryFilter))]
        [ProducesResponseType(typeof(ApplicationLookupResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status501NotImplemented)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApplicationLookupResponse>> Lookup(
            [FromRoute] ApplicationLookupRoute route,
            [FromBody] ApplicationLookupRequest request,
            [FromHeader(Name = HttpHeaderNames.AcceptLanguage)] string? languageCode,
            CancellationToken ct)
        {
            var response = await orchestrator.ResolveLookupAsync(route.SourceKey, request, languageCode, ct);
            return Ok(response);
        }

        /// <summary>
        /// Executes a configured server-side validation rule for the supplied field value.
        /// </summary>
        /// <remarks>
        /// Use the <c>validatorKey</c> referenced by a field's <c>apiValidation</c> metadata. This is intended for
        /// provider-backed validation that cannot be fully replicated in the browser.
        /// </remarks>
        [HttpPost(ApplicationApiConstants.Path.Validation + "/{validatorKey}")]
        [ServiceFilter(typeof(ConditionalAntiforgeryFilter))]
        [ProducesResponseType(typeof(ApplicationValidationResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status501NotImplemented)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApplicationValidationResponse>> Validate(
            [FromRoute] ApplicationValidationRoute route,
            [FromBody] ApplicationValidationRequest request,
            [FromHeader(Name = HttpHeaderNames.AcceptLanguage)] string? languageCode,
            CancellationToken ct)
        {
            var response = await orchestrator.ValidateAsync(route.ValidatorKey, request, languageCode, ct);
            return Ok(response);
        }
    }
}
