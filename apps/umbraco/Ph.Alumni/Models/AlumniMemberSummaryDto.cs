namespace Ph.Alumni.Models;

/// <summary>
/// Minimum payload to render one row in the member directory (team page,
/// future filter pages). Email and richer profile fields are intentionally
/// excluded — the directory is browsable by all active alumni, so it should
/// only expose what's safe to publish to peers.
/// </summary>
public sealed class AlumniMemberSummaryDto
{
    public Guid AlumniKey { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? LastPosition { get; set; }
}
