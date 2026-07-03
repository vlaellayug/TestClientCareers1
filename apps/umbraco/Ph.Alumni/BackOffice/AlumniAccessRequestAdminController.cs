using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.Alumni.Models;
using Ph.Alumni.Services;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Alumni.BackOffice;

/// <summary>
/// Back-office (CMS-user-only) endpoints for the alumni access-request queue.
/// Inherits from <see cref="UmbracoAuthorizedApiController"/> so every action
/// requires a valid Umbraco back-office cookie — the headless front-end's
/// alumni bearer token does NOT grant access here, and this controller is
/// not part of the Content API's OpenAPI surface.
/// </summary>
[PluginController("Ph")]
public sealed class AlumniAccessRequestAdminController : UmbracoAuthorizedApiController
{
    private readonly IAlumniAccessRequestService service;
    private readonly IBackOfficeSecurityAccessor backOfficeSecurity;
    private readonly ILogger<AlumniAccessRequestAdminController> logger;

    public AlumniAccessRequestAdminController(
        IAlumniAccessRequestService service,
        IBackOfficeSecurityAccessor backOfficeSecurity,
        ILogger<AlumniAccessRequestAdminController> logger)
    {
        this.service = service;
        this.backOfficeSecurity = backOfficeSecurity;
        this.logger = logger;
    }

    // Pagination bounds — mirror AlumniAdminController so caller-supplied
    // values can't drive a bad / expensive query against the DAL.
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 200;

    /// <summary>List access requests in PendingApproval, oldest first.</summary>
    public async Task<IActionResult> Pending(int pageIndex = 0, int pageSize = DefaultPageSize, CancellationToken ct = default)
    {
        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        var rows = await service.ListPendingAsync(pageIndex, pageSize, ct);
        var items = rows.Select(r => new AlumniAccessRequestListItemDto(
            r.Key, r.Email, r.FirstName, r.LastName, r.LastPosition, r.Reason, r.CreatedAt)).ToList();
        return new JsonResult(new
        {
            items,
            pageIndex,
            pageSize,
            count = items.Count,
        });
    }

    /// <summary>
    /// Approve a pending request. Stamps the approving back-office user's id,
    /// flips status to PendingActivation, and triggers the activation email.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Approve(Guid key, CancellationToken ct = default)
    {
        var approvingUserId = backOfficeSecurity.BackOfficeSecurity?.CurrentUser?.Id ?? 0;
        var result = await service.ApproveAsync(key, approvingUserId, ct);

        // Audit trail: service logs the row mutation; this captures the
        // acting back-office user, which the service doesn't see.
        if (result == AlumniAccessRequestActionResult.Success)
        {
            logger.LogInformation("[AlumniAccessRequest] User {AdminId} approved request {AlumniKey}", approvingUserId, key);
        }
        else
        {
            logger.LogWarning("[AlumniAccessRequest] User {AdminId} approve on {AlumniKey} ended with {Result}", approvingUserId, key, result);
        }

        return result switch
        {
            AlumniAccessRequestActionResult.Success => Ok(new { approved = true, key }),
            AlumniAccessRequestActionResult.NotFound => NotFound(),
            AlumniAccessRequestActionResult.NotPending => Conflict(new { code = "NOT_PENDING", message = "This request is no longer in PendingApproval." }),
            AlumniAccessRequestActionResult.ActivationPageMissing => UnprocessableEntity(new
            {
                code = "ACTIVATION_PAGE_MISSING",
                message = "The Alumni activation page is not published in this alumni's culture, so the activation email would have a dead link. Publish Content > Home > Alumni in the right language, then re-approve.",
            }),
            _ => StatusCode(500),
        };
    }

    /// <summary>Reject a pending request — deletes the row entirely.</summary>
    [HttpPost]
    public async Task<IActionResult> Reject(Guid key, CancellationToken ct = default)
    {
        var rejectingUserId = backOfficeSecurity.BackOfficeSecurity?.CurrentUser?.Id ?? 0;
        var result = await service.RejectAsync(key, ct);

        if (result == AlumniAccessRequestActionResult.Success)
        {
            logger.LogInformation("[AlumniAccessRequest] User {AdminId} rejected request {AlumniKey}", rejectingUserId, key);
        }
        else
        {
            logger.LogWarning("[AlumniAccessRequest] User {AdminId} reject on {AlumniKey} ended with {Result}", rejectingUserId, key, result);
        }

        return result switch
        {
            AlumniAccessRequestActionResult.Success => Ok(new { rejected = true, key }),
            AlumniAccessRequestActionResult.NotFound => NotFound(),
            AlumniAccessRequestActionResult.NotPending => Conflict(new { code = "NOT_PENDING", message = "Only PendingApproval requests can be rejected." }),
            _ => StatusCode(500),
        };
    }
}
