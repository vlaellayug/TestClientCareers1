using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.Alumni.Data;
using Ph.Alumni.Models;
using Ph.Alumni.Services;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Alumni.BackOffice;

[PluginController("Ph")]
public sealed class AlumniAdminController : UmbracoAuthorizedApiController
{
    private readonly IAlumniDataAccess dal;
    private readonly IAlumniTagService tags;
    private readonly IAlumniHistoricalTeamService teams;
    private readonly IBackOfficeSecurityAccessor backOfficeSecurity;
    private readonly ILogger<AlumniAdminController> logger;

    public AlumniAdminController(
        IAlumniDataAccess dal,
        IAlumniTagService tags,
        IAlumniHistoricalTeamService teams,
        IBackOfficeSecurityAccessor backOfficeSecurity,
        ILogger<AlumniAdminController> logger)
    {
        this.dal = dal;
        this.tags = tags;
        this.teams = teams;
        this.backOfficeSecurity = backOfficeSecurity;
        this.logger = logger;
    }

    // Pagination bounds for the admin list. MaxPageSize matches the AngularJS
    // back-office grid's max page size; anything larger would be a UI bug or
    // an admin probing for cheap denial of service.
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 200;

    public async Task<IActionResult> List(int pageIndex = 0, int pageSize = DefaultPageSize, string? search = null, CancellationToken ct = default)
    {
        // Normalise caller-supplied paging so a negative index or a huge
        // pageSize can't drive a bad / expensive query against the DAL.
        pageIndex = Math.Max(0, pageIndex);
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        // Members list represents alumni who have at least been approved.
        // PendingApproval rows live in the Access Requests queue instead,
        // so excluding them here keeps the two views non-overlapping.
        var sw = Stopwatch.StartNew();
        var total = await dal.CountAsync(search, AlumniStatus.PendingApproval, ct);
        var rows = await dal.ListPagedAsync(pageIndex, pageSize, search, AlumniStatus.PendingApproval, ct);
        sw.Stop();
        return new JsonResult(new AlumniListPageDto
        {
            Items = rows.Select(r => new AlumniListItemDto
            {
                Id = r.Id,
                Key = r.Key,
                Email = r.Email,
                FirstName = r.FirstName,
                LastName = r.LastName,
                LastPosition = r.LastPosition,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
            }).ToList(),
            TotalItems = total,
            PageIndex = pageIndex,
            PageSize = pageSize,
            QueryMs = sw.ElapsedMilliseconds,
        });
    }

    // Named GetByKey rather than Get so the ASP.NET Core convention router
    // resolves the URL segment /AlumniAdmin/GetByKey. A method literally named
    // "Get" is treated as the controller's default GET handler at the controller
    // root and won't match /AlumniAdmin/Get?key=…
    public async Task<IActionResult> GetByKey(Guid key, CancellationToken ct = default)
    {
        var rec = await dal.GetByKeyAsync(key, ct);
        if (rec is null) return NotFound();
        return new JsonResult(Map(rec));
    }

    /// <summary>
    /// Permanently delete an alumni row in any state. Cascades to the
    /// hdAlumniTag / hdAlumniHistoricalTeam join rows via the FK definitions
    /// in V_001. Existing bearer tokens issued to this alumni become useless
    /// on the next request because AlumniAccessRequirement re-resolves sub
    /// against hdAlumni and rejects when the row is gone.
    /// </summary>
    /// <remarks>
    /// Sibling to AlumniAccessRequestAdminController.Reject, which deletes a
    /// PendingApproval row from the Access Requests queue. This endpoint
    /// covers every other state (PendingActivation, Active, LockedOut,
    /// Disabled) and is reachable from the Members list.
    /// </remarks>
    [HttpDelete]
    public async Task<IActionResult> Delete(Guid key, CancellationToken ct = default)
    {
        var rec = await dal.GetByKeyAsync(key, ct);
        if (rec is null) return NotFound();

        // PendingApproval rows belong to the Access Requests workflow and are
        // deleted through AlumniAccessRequestAdminController.Reject (which
        // logs the action as a rejection, not a generic delete). Refuse here
        // so the API matches the UI: the Members list filters PendingApproval
        // out via excludeStatus, so a request that gets this far is either
        // a direct API caller using the wrong endpoint or a UI bug.
        if (rec.StatusEnum == AlumniStatus.PendingApproval)
        {
            return Conflict(new
            {
                code = "USE_REJECT_ENDPOINT",
                message = "PendingApproval rows must be deleted via the Access Requests tree (Reject), not the Members admin Delete.",
            });
        }

        var adminId = backOfficeSecurity.BackOfficeSecurity?.CurrentUser?.Id ?? 0;
        await dal.DeleteAsync(rec.Id, ct);
        logger.LogInformation(
            "[AlumniAdmin] User {AdminId} deleted alumni {AlumniKey} ({Email})",
            adminId, rec.Key, rec.Email);

        return new JsonResult(new { deleted = true, key });
    }

    [HttpPut]
    public async Task<IActionResult> Update(Guid key, [FromBody] AlumniDetailDto dto, CancellationToken ct = default)
    {
        if (dto is null) return BadRequest(new { code = "INVALID_REQUEST", message = "Request body is required." });
        // Refuse status bytes that aren't part of the AlumniStatus enum.
        // dto.Status is byte, so without this check a client could persist
        // an out-of-range value that later breaks status-based branching.
        if (!Enum.IsDefined(typeof(AlumniStatus), dto.Status))
        {
            return BadRequest(new { code = "INVALID_STATUS", message = $"Status {dto.Status} is not a valid AlumniStatus." });
        }

        var rec = await dal.GetByKeyAsync(key, ct);
        if (rec is null) return NotFound();

        // Status transitions through this endpoint are restricted to the
        // safe admin-override set among "live" states (Active, LockedOut,
        // Disabled). Anything involving PendingApproval or PendingActivation
        // must go through the dedicated workflow endpoints
        // (AlumniAccessRequestAdminController.Approve / Reject and the public
        // activation flow) so audit fields, the activation email, the
        // activation token, and the password-set step are not bypassed by
        // a direct PUT. A "no change" submit (current == requested) is
        // always allowed because admin updates of profile fields would
        // otherwise have to know the current status first.
        var currentStatus = (AlumniStatus)rec.Status;
        var requestedStatus = (AlumniStatus)dto.Status;
        if (currentStatus != requestedStatus && !IsAllowedStatusTransition(currentStatus, requestedStatus))
        {
            return BadRequest(new
            {
                code = "INVALID_STATUS_TRANSITION",
                message = $"Status cannot be changed from {currentStatus} to {requestedStatus} via this endpoint. Use Approve / Reject for PendingApproval, and the activation flow for PendingActivation.",
            });
        }

        rec.FirstName = dto.FirstName;
        rec.LastName = dto.LastName;
        rec.LastPosition = dto.LastPosition;
        rec.Location = dto.Location;
        rec.Biography = dto.Biography;
        rec.VideoUrl = dto.VideoUrl;
        rec.LinkUrl = dto.LinkUrl;
        rec.Department = dto.Department;
        rec.LastEmployedDate = dto.LastEmployedDate;
        rec.PreferredCulture = string.IsNullOrWhiteSpace(dto.PreferredCulture) ? null : dto.PreferredCulture.Trim();
        rec.Status = dto.Status;
        await dal.UpdateAsync(rec, ct);
        return new JsonResult(Map(rec));
    }

    // ----- Tags -----

    /// <summary>Full tag list (admin picker source).</summary>
    public async Task<IActionResult> Tags(CancellationToken ct = default)
    {
        var list = await tags.ListAvailableAsync(culture: null, ct);
        return new JsonResult(list);
    }

    /// <summary>Tags currently assigned to one alumni.</summary>
    public async Task<IActionResult> TagsForAlumni(Guid key, CancellationToken ct = default)
    {
        var rec = await dal.GetByKeyAsync(key, ct);
        if (rec is null) return NotFound();
        var list = await tags.GetForAlumniAsync(rec.Id, culture: null, ct);
        return new JsonResult(list);
    }

    /// <summary>Replace the tag set for one alumni (admin override).</summary>
    [HttpPost]
    public async Task<IActionResult> SetTagsForAlumni(Guid key, [FromBody] AlumniSetTagsRequest body, CancellationToken ct = default)
    {
        if (body is null) return BadRequest();
        var rec = await dal.GetByKeyAsync(key, ct);
        if (rec is null) return NotFound();
        await tags.SetTagsAsync(rec.Id, body.TagKeys ?? Array.Empty<Guid>(), ct);
        var list = await tags.GetForAlumniAsync(rec.Id, culture: null, ct);
        return new JsonResult(list);
    }

    // ----- Historical Teams -----

    /// <summary>Full historical-team list (admin picker source).</summary>
    public async Task<IActionResult> HistoricalTeams(CancellationToken ct = default)
    {
        var list = await teams.ListAvailableAsync(culture: null, ct);
        return new JsonResult(list);
    }

    /// <summary>Historical teams currently assigned to one alumni.</summary>
    public async Task<IActionResult> HistoricalTeamsForAlumni(Guid key, CancellationToken ct = default)
    {
        var rec = await dal.GetByKeyAsync(key, ct);
        if (rec is null) return NotFound();
        var list = await teams.GetForAlumniAsync(rec.Id, culture: null, ct);
        return new JsonResult(list);
    }

    /// <summary>Replace the historical-team set for one alumni (admin only).</summary>
    [HttpPost]
    public async Task<IActionResult> SetHistoricalTeamsForAlumni(Guid key, [FromBody] AlumniSetHistoricalTeamsRequest body, CancellationToken ct = default)
    {
        if (body is null) return BadRequest();
        var rec = await dal.GetByKeyAsync(key, ct);
        if (rec is null) return NotFound();
        await teams.SetHistoricalTeamsAsync(rec.Id, body.TeamKeys ?? Array.Empty<Guid>(), ct);
        var list = await teams.GetForAlumniAsync(rec.Id, culture: null, ct);
        return new JsonResult(list);
    }

    /// <summary>
    /// Whitelist of "live state" admin transitions that can safely happen
    /// through the generic Update PUT. Anything involving PendingApproval
    /// or PendingActivation must go through the dedicated workflow
    /// endpoints so audit + email + token + password-set steps are not
    /// bypassed.
    /// </summary>
    private static bool IsAllowedStatusTransition(AlumniStatus from, AlumniStatus to) =>
        (from, to) switch
        {
            (AlumniStatus.Active, AlumniStatus.LockedOut) => true,
            (AlumniStatus.Active, AlumniStatus.Disabled) => true,
            (AlumniStatus.LockedOut, AlumniStatus.Active) => true,
            (AlumniStatus.LockedOut, AlumniStatus.Disabled) => true,
            (AlumniStatus.Disabled, AlumniStatus.Active) => true,
            (AlumniStatus.Disabled, AlumniStatus.LockedOut) => true,
            _ => false,
        };

    private static AlumniDetailDto Map(AlumniRecord r) => new()
    {
        Id = r.Id,
        Key = r.Key,
        Email = r.Email,
        FirstName = r.FirstName,
        LastName = r.LastName,
        LastPosition = r.LastPosition,
        Location = r.Location,
        Biography = r.Biography,
        VideoUrl = r.VideoUrl,
        LinkUrl = r.LinkUrl,
        Department = r.Department,
        LastEmployedDate = r.LastEmployedDate,
        PreferredCulture = r.PreferredCulture,
        Reason = r.Reason,
        Status = r.Status,
        FailedAttempts = r.FailedAttempts,
        CreatedAt = r.CreatedAt,
        UpdatedAt = r.UpdatedAt,
        ApprovedAt = r.ApprovedAt,
        ApprovedByUserId = r.ApprovedByUserId,
        LastLoginAt = r.LastLoginAt,
    };
}
