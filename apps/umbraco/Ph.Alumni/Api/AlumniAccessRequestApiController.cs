using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.Alumni.Models;
using Ph.Alumni.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;

namespace Ph.Alumni.Api;

/// <summary>
/// Server-to-server endpoint that accepts alumni access-request submissions
/// from the Next.js front-end. Gated by the standard Content API key via the
/// inherited <see cref="ApiAccessAttribute"/> on
/// <see cref="ApiControllerBase"/>; not exposed for direct browser calls.
/// The admin actions (approve / reject / list pending) are NOT here — they
/// live on a back-office-authorized controller in
/// <see cref="AlumniAccessRequestAdminController"/> and are not part of the
/// headless surface.
/// </summary>
[ApiVersion(ApiConstants.Version.V1)]
[VersionedContentApiRoute("alumni/access-requests")]
[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Alumni)]
public sealed class AlumniAccessRequestApiController : ApiControllerBase
{
    private readonly IAlumniAccessRequestService service;
    private readonly ILogger<AlumniAccessRequestApiController> logger;

    public AlumniAccessRequestApiController(
        IHttpContextAccessor httpContextAccessor,
        IAlumniAccessRequestService service,
        ILogger<AlumniAccessRequestApiController> logger)
        : base(httpContextAccessor)
    {
        this.service = service;
        this.logger = logger;
    }

    /// <summary>
    /// Submit a new access request. Returns 202 Accepted regardless of whether
    /// the email was new or already on file — anti-enumeration so the response
    /// can't be used to discover which addresses are alumni.
    /// </summary>
    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Submit([FromBody] AlumniAccessRequestSubmitDto body, CancellationToken ct)
    {
        if (body is null)
        {
            // Likely a misconfigured client or a probe. Warn so a sudden
            // burst is visible without polluting logs with normal traffic.
            logger.LogWarning("[AlumniAccessRequest] Submit received with null body");
            return BadRequest(new { code = "INVALID_REQUEST", message = "Request body is required." });
        }
        if (!ModelState.IsValid)
        {
            logger.LogWarning("[AlumniAccessRequest] Submit failed model validation ({ErrorCount} errors)", ModelState.ErrorCount);
            return BadRequest(new { code = "INVALID_REQUEST", errors = ModelState });
        }

        var outcome = await service.SubmitAsync(
            new AlumniAccessRequestSubmission(
                body.Email,
                body.FirstName,
                body.LastName,
                body.LastPosition,
                body.Reason,
                PreferredCulture: AcceptLanguage.FirstOrDefault(Request),
                Department: body.Department,
                LastEmployedDate: body.LastEmployedDate),
            ct);

        if (outcome.Result == AlumniAccessRequestSubmitResult.InvalidInput)
        {
            logger.LogWarning("[AlumniAccessRequest] Submit rejected as InvalidInput");
            return BadRequest(new { code = "INVALID_REQUEST", message = "Email is required." });
        }

        // Return 202 for both new submissions and duplicates — the response
        // shape is identical so the front-end can't tell which one happened.
        // No user-facing copy in the body: this is a headless multilingual
        // product, so the confirmation message belongs in the front-end's
        // own content tree, not baked into an English string here.
        return Accepted(new { received = true });
    }

}
