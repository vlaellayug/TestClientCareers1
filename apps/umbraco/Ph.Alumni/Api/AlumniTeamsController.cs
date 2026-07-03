using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.Alumni.Data;
using Ph.Alumni.Models;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;

namespace Ph.Alumni.Api;

/// <summary>
/// Anonymous tile-count surface for the historical-team listing page.
/// Returns one row per requested key (count 0 for unknown teams), so the
/// listing page can render member badges deterministically off a single
/// round-trip. Member identities themselves remain behind
/// <see cref="AlumniDirectoryController"/>'s [AlumniAccess] gate.
/// </summary>
[ApiVersion(ApiConstants.Version.V1)]
[VersionedContentApiRoute("alumni/teams")]
[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Alumni)]
[AllowAnonymous]
public sealed class AlumniTeamsController : ApiControllerBase
{
    private const int MaxKeysPerRequest = 100;
    // 36 chars per Guid + 1 comma + whitespace = ~38 per key. 100 keys with
    // generous slack rounds up to 4096. The cap exists so an anonymous
    // caller cannot allocate and parse a multi-megabyte query string before
    // we get to the MaxKeysPerRequest enforcement below.
    private const int MaxKeysQueryLength = 4096;

    private readonly IAlumniDataAccess dal;

    public AlumniTeamsController(IHttpContextAccessor httpContextAccessor, IAlumniDataAccess dal)
        : base(httpContextAccessor)
    {
        this.dal = dal;
    }

    /// <summary>
    /// Returns active-alumni counts for the requested historical-team keys.
    /// Always emits one row per supplied key (count <c>0</c> for unknown teams)
    /// so the listing page can render badges deterministically off a single
    /// round-trip.
    /// </summary>
    /// <param name="keys">Comma-separated list of team GUIDs. Empty / missing returns an empty array.</param>
    [HttpGet("counts")]
    [ProducesResponseType(typeof(AlumniTeamCountDto[]), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Counts([FromQuery] string? keys, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(keys))
        {
            return Ok(Array.Empty<AlumniTeamCountDto>());
        }

        if (keys.Length > MaxKeysQueryLength)
        {
            return BadRequest(new { code = "QUERY_TOO_LARGE", message = $"keys query is too long (max {MaxKeysQueryLength} chars)." });
        }

        var parsed = new List<Guid>();
        foreach (var raw in keys.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Guid.TryParse(raw, out var g))
            {
                return BadRequest(new { code = "INVALID_TEAM_KEY", message = $"Invalid GUID: {raw}" });
            }
            parsed.Add(g);
        }

        var uniqueKeys = parsed.Distinct().ToList();
        if (uniqueKeys.Count > MaxKeysPerRequest)
        {
            return BadRequest(new { code = "TOO_MANY_KEYS", message = $"Maximum {MaxKeysPerRequest} keys per request" });
        }

        var counts = await dal.CountActiveByTeamKeysAsync(uniqueKeys, ct);
        var payload = uniqueKeys
            .Select(k => new AlumniTeamCountDto { TeamKey = k, Count = counts.TryGetValue(k, out var n) ? n : 0 })
            .ToArray();

        return Ok(payload);
    }
}
