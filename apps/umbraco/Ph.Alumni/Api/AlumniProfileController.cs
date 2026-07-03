using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.Alumni.Auth;
using Ph.Alumni.Data;
using Ph.Alumni.Models;
using Ph.Alumni.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;

namespace Ph.Alumni.Api;

/// <summary>
/// Headless profile API for authenticated alumni. Gated by <see cref="AlumniAccessAttribute"/>
/// — bearer token issued by <c>AlumniTokenController</c> required, real Umbraco
/// member tokens are rejected.
/// </summary>
[ApiVersion(ApiConstants.Version.V1)]
[VersionedContentApiRoute("alumni/profile")]
[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Alumni)]
[AlumniAccess]
public sealed class AlumniProfileController : ApiControllerBase
{
    private readonly IAlumniDataAccess dal;
    private readonly IAlumniTagService tags;
    private readonly IAlumniHistoricalTeamService teams;
    private readonly ILogger<AlumniProfileController> logger;

    public AlumniProfileController(
        IHttpContextAccessor httpContextAccessor,
        IAlumniDataAccess dal,
        IAlumniTagService tags,
        IAlumniHistoricalTeamService teams,
        ILogger<AlumniProfileController> logger)
        : base(httpContextAccessor)
    {
        this.dal = dal;
        this.tags = tags;
        this.teams = teams;
        this.logger = logger;
    }

    /// <summary>
    /// Returns the authenticated alumni's profile, including assigned tags and
    /// historical teams. Tag and team copy is rendered in the culture resolved
    /// from <c>Accept-Language</c> (with a fall back to the alumni's stored
    /// preferred culture).
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(typeof(AlumniProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var alumni = await ResolveCurrentAlumniAsync(ct);
        if (alumni is null) return NotFound();

        var culture = ResolveCulture(alumni);
        var assignedTags = await tags.GetForAlumniAsync(alumni.Id, culture, ct);
        var assignedTeams = await teams.GetForAlumniAsync(alumni.Id, culture, ct);
        return Ok(ToDto(alumni, assignedTags, assignedTeams));
    }

    /// <summary>
    /// Partially updates the authenticated alumni's profile. PATCH semantics:
    /// a property present on the body overwrites the stored value (empty string
    /// clears it); an absent / null property is left untouched. Tag updates are
    /// applied independently via the join table (null leaves tags as-is, empty
    /// array clears them).
    /// </summary>
    [HttpPatch("")]
    [ProducesResponseType(typeof(AlumniProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update([FromBody] AlumniProfileUpdateRequest body, CancellationToken ct)
    {
        if (body is null) return BadRequest(new { error = "request body is required" });

        var alumni = await ResolveCurrentAlumniAsync(ct);
        if (alumni is null) return NotFound();

        // PATCH semantics: a property present on the body overwrites the stored value
        // (empty string = clear). System.Text.Json deserialises absent properties to null,
        // so null here means "client did not send this field — leave it alone".
        if (body.FirstName is not null) alumni.FirstName = NullIfEmpty(body.FirstName);
        if (body.LastName is not null) alumni.LastName = NullIfEmpty(body.LastName);
        if (body.LastPosition is not null) alumni.LastPosition = NullIfEmpty(body.LastPosition);
        if (body.Location is not null) alumni.Location = NullIfEmpty(body.Location);
        if (body.Biography is not null) alumni.Biography = NullIfEmpty(body.Biography);
        if (body.VideoUrl is not null) alumni.VideoUrl = NullIfEmpty(body.VideoUrl);
        if (body.LinkUrl is not null) alumni.LinkUrl = NullIfEmpty(body.LinkUrl);
        if (body.Department is not null) alumni.Department = NullIfEmpty(body.Department);
        if (body.LastEmployedDate is not null) alumni.LastEmployedDate = NullIfEmpty(body.LastEmployedDate);

        // Tags are stored in a separate join table on a separate scope, so
        // they can't share a transaction with the profile update. Apply tags
        // first because SetTagsAsync is "replace the whole set" semantics,
        // which is idempotent: a caller retrying after a profile-save failure
        // re-applies the same tag set with no extra effect. The reverse order
        // would leave the profile persisted but the tag set out of sync if
        // SetTagsAsync threw, and the caller would have no way to know which
        // half landed.
        // Null = "client did not send tagKeys, leave as-is". Empty array = "clear all tags".
        if (body.TagKeys is not null)
        {
            await tags.SetTagsAsync(alumni.Id, body.TagKeys, ct);
        }

        await dal.UpdateAsync(alumni, ct);

        var culture = ResolveCulture(alumni);
        var assignedTags = await tags.GetForAlumniAsync(alumni.Id, culture, ct);
        var assignedTeams = await teams.GetForAlumniAsync(alumni.Id, culture, ct);
        return Ok(ToDto(alumni, assignedTags, assignedTeams));
    }

    /// <summary>
    /// Pick the culture to render tag / team copy in: Accept-Language wins
    /// (first entry), then the alumni's stored PreferredCulture, then null
    /// (which lets Umbraco fall back to the site default via Fallback.ToLanguage).
    /// </summary>
    private string? ResolveCulture(AlumniRecord alumni)
        => AcceptLanguage.FirstOrDefault(Request)
            ?? (string.IsNullOrWhiteSpace(alumni.PreferredCulture) ? null : alumni.PreferredCulture);

    /// <summary>
    /// Read the alumni's key from the bearer principal's <c>sub</c> claim
    /// (OIDC standard; set by the token controller to <c>alumni.Key</c>) and
    /// load the matching row.
    /// </summary>
    private async Task<AlumniRecord?> ResolveCurrentAlumniAsync(CancellationToken ct)
    {
        var keyClaim = User.FindFirst(OpenIddict.Abstractions.OpenIddictConstants.Claims.Subject)?.Value;
        if (!Guid.TryParse(keyClaim, out var key))
        {
            logger.LogWarning("[AlumniProfile] Authenticated principal had no parseable alumni key claim.");
            return null;
        }
        return await dal.GetByKeyAsync(key, ct);
    }

    private static AlumniProfileDto ToDto(
        AlumniRecord r,
        IReadOnlyList<AlumniTagDto> assignedTags,
        IReadOnlyList<AlumniHistoricalTeamSummaryDto> assignedTeams) => new(
        Key: r.Key,
        Email: r.Email,
        FirstName: r.FirstName,
        LastName: r.LastName,
        LastPosition: r.LastPosition,
        Location: r.Location,
        Biography: r.Biography,
        VideoUrl: r.VideoUrl,
        LinkUrl: r.LinkUrl,
        Department: r.Department,
        LastEmployedDate: r.LastEmployedDate,
        Tags: assignedTags,
        HistoricalTeams: assignedTeams);

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
