using System.ComponentModel.DataAnnotations;

namespace Ph.Alumni.Models;

/// <summary>Profile shape returned by <c>GET /alumni/profile</c>.</summary>
public sealed record AlumniProfileDto(
    Guid Key,
    string Email,
    string? FirstName,
    string? LastName,
    string? LastPosition,
    string? Location,
    string? Biography,
    string? VideoUrl,
    string? LinkUrl,
    string? Department,
    string? LastEmployedDate,
    IReadOnlyList<AlumniTagDto> Tags,
    IReadOnlyList<AlumniHistoricalTeamSummaryDto> HistoricalTeams);

/// <summary>
/// Body for <c>PATCH /alumni/profile</c>. Treated as a full-state update of
/// the editable fields — every property the client sends overwrites the
/// stored value (use empty string to clear). Email is intentionally absent;
/// it's never editable through this endpoint.
///
/// <see cref="TagKeys"/> is the only collection field — when present, it
/// replaces the alumni's tag set in full. Null means "client did not send
/// this field — leave tags alone". Empty array means "clear all tags".
///
/// Length caps mirror the hdAlumni column widths so oversized input fails
/// at model binding with a clear 400 instead of blowing up later in the DAL.
/// Biography has no DB cap (nvarchar(max)) so we apply a generous in-memory
/// limit to bound request size.
/// </summary>
public sealed class AlumniProfileUpdateRequest
{
    [MaxLength(128)] public string? FirstName { get; set; }
    [MaxLength(128)] public string? LastName { get; set; }
    [MaxLength(256)] public string? LastPosition { get; set; }
    [MaxLength(256)] public string? Location { get; set; }
    [MaxLength(8000)] public string? Biography { get; set; }
    [MaxLength(1000)] public string? VideoUrl { get; set; }
    [MaxLength(1000)] public string? LinkUrl { get; set; }
    [MaxLength(256)] public string? Department { get; set; }
    [MaxLength(64)] public string? LastEmployedDate { get; set; }
    public Guid[]? TagKeys { get; set; }
}
