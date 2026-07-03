namespace Ph.Alumni.Models;

/// <summary>
/// Wire shape for one historical team attached to an alumni. The front-end
/// renders these as cards (clicking through to the full team CMS page via
/// <see cref="Url"/>). <see cref="MastImageUrl"/> is the hero thumbnail if
/// authored, otherwise null — the front-end can fall back to a placeholder.
/// </summary>
public sealed class AlumniHistoricalTeamSummaryDto
{
    public Guid Key { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string? MastImageUrl { get; set; }
}
