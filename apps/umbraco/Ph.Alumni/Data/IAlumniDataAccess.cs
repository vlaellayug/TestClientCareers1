namespace Ph.Alumni.Data;

public interface IAlumniDataAccess
{
    Task<AlumniRecord?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<AlumniRecord?> GetByKeyAsync(Guid key, CancellationToken ct = default);
    Task<AlumniRecord?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<long> CountAsync(string? search = null, AlumniStatus? excludeStatus = null, CancellationToken ct = default);
    Task<IReadOnlyList<AlumniRecord>> ListPagedAsync(int pageIndex, int pageSize, string? search = null, AlumniStatus? excludeStatus = null, CancellationToken ct = default);
    Task InsertAsync(AlumniRecord record, CancellationToken ct = default);
    Task UpdateAsync(AlumniRecord record, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<AlumniRecord>> ListByStatusAsync(AlumniStatus status, int pageIndex, int pageSize, CancellationToken ct = default);

    // ----- Tag join (hdAlumniTag) -----

    /// <summary>Returns the tag node keys currently assigned to the given alumni.</summary>
    Task<IReadOnlyList<Guid>> GetTagKeysAsync(int alumniId, CancellationToken ct = default);

    /// <summary>
    /// Replaces the alumni's tag set: deletes the existing rows and inserts
    /// the supplied keys in a single scope. De-duplicates input. No-ops for
    /// an unchanged set are not optimised — we just always rewrite.
    /// </summary>
    Task ReplaceTagsAsync(int alumniId, IEnumerable<Guid> tagKeys, CancellationToken ct = default);

    // ----- Historical team join (hdAlumniHistoricalTeam) -----

    /// <summary>Returns the historical-team node keys currently assigned to the given alumni.</summary>
    Task<IReadOnlyList<Guid>> GetHistoricalTeamKeysAsync(int alumniId, CancellationToken ct = default);

    /// <summary>
    /// Replaces the alumni's historical-team set. Same semantics as
    /// <see cref="ReplaceTagsAsync"/>: delete current rows, insert the
    /// supplied (de-duplicated) keys in one scope.
    /// </summary>
    Task ReplaceHistoricalTeamsAsync(int alumniId, IEnumerable<Guid> teamKeys, CancellationToken ct = default);

    /// <summary>
    /// For each requested team key returns the number of <c>Active</c> alumni
    /// attached to that team via <c>hdAlumniHistoricalTeam</c>. Unknown or
    /// orphaned keys come back with a count of 0 so callers can render a
    /// "0 members" tile without a second round trip.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, int>> CountActiveByTeamKeysAsync(IEnumerable<Guid> teamKeys, CancellationToken ct = default);

    // ----- Directory search -----

    /// <summary>
    /// Paged search across <c>Active</c> alumni. Joins on tag / team join
    /// tables only when the corresponding filter is supplied, so the common
    /// "team page" case (team filter only) hits a single indexed join.
    /// </summary>
    Task<PagedResult<AlumniRecord>> SearchDirectoryAsync(AlumniDirectoryFilter filter, int pageIndex, int pageSize, CancellationToken ct = default);
}
