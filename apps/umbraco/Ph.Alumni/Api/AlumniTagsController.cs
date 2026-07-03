using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.Alumni.Auth;
using Ph.Alumni.Models;
using Ph.Alumni.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;

namespace Ph.Alumni.Api;

/// <summary>
/// Read-only endpoint that returns the full alumni-tag list. Used by the
/// headless profile editor to populate the tag picker. Restricted to
/// authenticated alumni so the taxonomy isn't a public enumeration target.
/// </summary>
[ApiVersion(ApiConstants.Version.V1)]
[VersionedContentApiRoute("alumni/tags")]
[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Alumni)]
[AlumniAccess]
public sealed class AlumniTagsController : ApiControllerBase
{
    private readonly IAlumniTagService tags;

    public AlumniTagsController(IHttpContextAccessor httpContextAccessor, IAlumniTagService tags)
        : base(httpContextAccessor)
    {
        this.tags = tags;
    }

    /// <summary>
    /// Returns the full alumni-tag taxonomy, with display copy rendered in the
    /// culture from <c>Accept-Language</c> (falling back to the site default).
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(typeof(IReadOnlyList<AlumniTagDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var list = await tags.ListAvailableAsync(AcceptLanguage.FirstOrDefault(Request), ct);
        return Ok(list);
    }
}
