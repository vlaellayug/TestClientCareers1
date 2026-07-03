using Ph.Alumni.Models;

namespace Ph.Alumni.Services;

/// <summary>
/// Resolves <c>team</c> content nodes attached to an alumni via the
/// <c>hdAlumniHistoricalTeam</c> join, and replaces that join set on admin
/// save. Teams are admin-assigned only — there is no member-facing
/// equivalent of <see cref="IAlumniTagService.SetTagsAsync"/>. The
/// <c>team</c> doc type is the existing site team page; Ph.Alumni does
/// not own it.
/// </summary>
public interface IAlumniHistoricalTeamService
{
    /// <summary>
    /// All published <c>team</c> nodes, ordered by name. Powers the
    /// back-office picker. The front-end has the standard Content API for
    /// rendering full team pages, but the admin Member-editor still needs
    /// a flat list to populate a chip picker.
    /// </summary>
    Task<IReadOnlyList<AlumniHistoricalTeamSummaryDto>> ListAvailableAsync(string? culture = null, CancellationToken ct = default);

    /// <summary>
    /// Teams currently attached to an alumni, resolved to summary DTOs in
    /// the supplied culture. Orphaned join rows (target node deleted or
    /// unpublished) are filtered out.
    /// </summary>
    Task<IReadOnlyList<AlumniHistoricalTeamSummaryDto>> GetForAlumniAsync(int alumniId, string? culture = null, CancellationToken ct = default);

    /// <summary>
    /// Replaces the alumni's team set with the supplied keys. Unknown /
    /// deleted keys are dropped before persistence. De-duplicates input.
    /// </summary>
    Task SetHistoricalTeamsAsync(int alumniId, IEnumerable<Guid> teamKeys, CancellationToken ct = default);
}
