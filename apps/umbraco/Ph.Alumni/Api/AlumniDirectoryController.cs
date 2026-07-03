using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.Alumni.Auth;
using Ph.Alumni.Data;
using Ph.Alumni.Models;
using Ph.Alumni.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;

namespace Ph.Alumni.Api;

/// <summary>
/// Public alumni-directory endpoint. Powers the "Member directory:
/// browsable from team pages" requirement — the team page calls this with
/// <c>?team={teamKey}</c>. Generic enough to support tag and free-text
/// filtering so future pages can reuse the same surface.
///
/// Restricted to authenticated alumni so the directory isn't a public
/// enumeration target.
/// </summary>
[ApiVersion(ApiConstants.Version.V1)]
[VersionedContentApiRoute("alumni/directory")]
[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Alumni)]
[AlumniAccess]
public sealed class AlumniDirectoryController : ApiControllerBase
{
    // Cap matches the widest sensible single name or position string in the
    // schema (256). Anything longer is junk that the LIKE-based search would
    // never match anyway, so reject it before reaching the DAL.
    private const int MaxSearchLength = 256;

    private readonly IAlumniDirectoryService directory;

    public AlumniDirectoryController(IHttpContextAccessor httpContextAccessor, IAlumniDirectoryService directory)
        : base(httpContextAccessor)
    {
        this.directory = directory;
    }

    /// <summary>
    /// Searches the alumni directory with optional free-text, tag, and team filters.
    /// Results are paged and ordered by the directory service.
    /// </summary>
    /// <param name="search">Free-text match against name / position / location.</param>
    /// <param name="tag">Filter to alumni assigned to any of the supplied tag keys.</param>
    /// <param name="team">Filter to alumni associated with the given historical team key.</param>
    /// <param name="pageIndex">Zero-based page index.</param>
    /// <param name="pageSize">Page size (capped by the directory service).</param>
    [HttpGet("")]
    [ProducesResponseType(typeof(PagedResult<AlumniMemberSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Search(
        [FromQuery] string? search,
        [FromQuery(Name = "tag")] Guid[]? tag,
        [FromQuery(Name = "team")] Guid? team,
        [FromQuery] int pageIndex = 0,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (search is not null && search.Length > MaxSearchLength)
        {
            return BadRequest(new { code = "SEARCH_TOO_LONG", message = $"search text exceeds {MaxSearchLength} characters" });
        }

        var filter = new AlumniDirectoryFilter(search, tag, team);
        var result = await directory.SearchAsync(filter, pageIndex, pageSize, ct);
        return Ok(result);
    }
}
