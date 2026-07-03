using Asp.Versioning;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.EasyApply.Abstractions.Constants;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Attributes;
using Ph.EasyApply.Api.Filters;
using Ph.EasyApply.Api.Models;
using Ph.EasyApply.Api.Services;

namespace Ph.EasyApply.Api.Controllers
{
    /// <summary>
    /// Handles generic application submission and antiforgery endpoints.
    /// </summary>
    [ApiVersion(ApplicationApiConstants.Version.V1)]
    [ApiExplorerSettings(GroupName = ApplicationApiConstants.RouteGroup.Application)]
    [VersionedApplicationApiRoute(ApplicationApiConstants.Path.Application)]
    [ApiController]
    [Produces("application/json")]
    [ServiceFilter(typeof(ApplicationApiExceptionFilter))]
    [ServiceFilter(typeof(ApplicationApiModelStateValidationFilter))]
    public sealed class ApplicationSubmissionApiController : ControllerBase
    {
        private readonly IApplicationSubmissionService submissionService;
        private readonly ISubmissionGroupProvider submissionGroupProvider;
        private readonly IAntiforgery antiforgery;

        public ApplicationSubmissionApiController(IApplicationSubmissionService submissionService, ISubmissionGroupProvider submissionGroupProvider, IAntiforgery antiforgery)
        {
            this.submissionService = submissionService;
            this.submissionGroupProvider = submissionGroupProvider;
            this.antiforgery = antiforgery;
        }

        /// <summary>
        /// Submits a generic application payload to the configured ATS adapter.
        /// </summary>
        /// <remarks>
        /// Validation and business failures return <see cref="ProblemDetails"/> with a stable
        /// <c>code</c> extension, optional field-level <c>errors</c>, and optional
        /// <c>upstreamStatus</c> when the downstream ATS response is relevant.
        /// </remarks>
        [HttpPost(ApplicationApiConstants.Path.Submissions)]
        [ServiceFilter(typeof(ConditionalAntiforgeryFilter))]
        [ProducesResponseType(typeof(ApplicationSubmitResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApplicationSubmitResponse>> Submit(
            [FromBody] ApplicationSubmitRequest request,
            [FromHeader(Name = HttpHeaderNames.AcceptLanguage)] string? languageCode,
            CancellationToken ct)
        {
            var submissionGroupId = submissionGroupProvider.GetOrCreate(HttpContext);
            var response = await submissionService.SubmitAsync(request, languageCode, submissionGroupId, ct);
            return Ok(response);
        }

        /// <summary>
        /// Generates an Antiforgery token for the client.
        /// The client must include this token in the 'RequestVerificationToken' header.
        /// </summary>
        /// <remarks>
        /// Call this before POST requests when the form contract indicates antiforgery is required. The server also
        /// stores the matching antiforgery cookie during this request, so clients must preserve both the cookie and header value.
        /// </remarks>
        [HttpGet(ApplicationApiConstants.Path.AntiforgeryToken)]
        [IgnoreAntiforgeryToken]
        [ProducesResponseType(typeof(AntiforgeryTokenResponse), StatusCodes.Status200OK)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public ActionResult<AntiforgeryTokenResponse> GetAntiforgeryToken()
        {
            var tokens = antiforgery.GetAndStoreTokens(HttpContext);
            return Ok(new AntiforgeryTokenResponse { Token = tokens.RequestToken });
        }
    }
}
