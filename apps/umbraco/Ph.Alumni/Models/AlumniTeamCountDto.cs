namespace Ph.Alumni.Models;

/// <summary>
/// Per-team active-alumni count returned by
/// <c>GET /alumni/teams/counts?keys=...</c>. One row per requested key,
/// even if the count is zero, so the front-end can render placeholder
/// tiles deterministically.
/// </summary>
public sealed record AlumniTeamCountDto
{
    public Guid TeamKey { get; init; }
    public int Count { get; init; }
}
