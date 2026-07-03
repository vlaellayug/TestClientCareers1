using NPoco;
using Ph.Alumni.Auth;

namespace Ph.Alumni.Data;

public sealed class AlumniDataAccess : IAlumniDataAccess
{
    private readonly Func<AlumniDbScope> scopeFactory;
    private readonly IClock clock;

    public AlumniDataAccess(Func<AlumniDbScope> scopeFactory, IClock clock)
    {
        this.scopeFactory = scopeFactory;
        this.clock = clock;
    }

    public async Task<AlumniRecord?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        using var s = scopeFactory();
        var result = await s.Database.SingleOrDefaultByIdAsync<AlumniRecord>(id);
        s.Complete();
        return result;
    }

    public async Task<AlumniRecord?> GetByKeyAsync(Guid key, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        using var s = scopeFactory();
        var result = await s.Database.SingleOrDefaultAsync<AlumniRecord>("WHERE [Key] = @0", key);
        s.Complete();
        return result;
    }

    public async Task<AlumniRecord?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        using var s = scopeFactory();
        var result = await s.Database.SingleOrDefaultAsync<AlumniRecord>("WHERE Email = @0", email);
        s.Complete();
        return result;
    }

    public async Task<long> CountAsync(string? search = null, AlumniStatus? excludeStatus = null, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        using var s = scopeFactory();
        var sql = new NPoco.Sql("SELECT COUNT(*) FROM hdAlumni");
        if (!string.IsNullOrWhiteSpace(search))
        {
            sql.Append("WHERE (Email LIKE @0 OR FirstName LIKE @0 OR LastName LIKE @0)", $"%{search}%");
        }
        if (excludeStatus.HasValue)
        {
            sql.Append(string.IsNullOrWhiteSpace(search) ? "WHERE Status <> @0" : "AND Status <> @0", (byte)excludeStatus.Value);
        }
        var result = await s.Database.ExecuteScalarAsync<long>(sql);
        s.Complete();
        return result;
    }

    public async Task<IReadOnlyList<AlumniRecord>> ListPagedAsync(int pageIndex, int pageSize, string? search = null, AlumniStatus? excludeStatus = null, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        using var s = scopeFactory();
        // NPoco.Page<T> with a Sql builder picks the right dialect (SQL
        // Server uses OFFSET/FETCH, SQLite uses LIMIT/OFFSET) and infers
        // the SELECT * FROM hdAlumni from AlumniRecord's [TableName].
        var sql = new NPoco.Sql();
        if (!string.IsNullOrWhiteSpace(search))
        {
            sql.Where("(Email LIKE @0 OR FirstName LIKE @0 OR LastName LIKE @0)", $"%{search}%");
        }
        if (excludeStatus.HasValue)
        {
            sql.Where("Status <> @0", (byte)excludeStatus.Value);
        }
        sql.OrderBy("Id");
        var page = await s.Database.PageAsync<AlumniRecord>(pageIndex + 1, pageSize, sql);
        s.Complete();
        return page.Items;
    }

    public async Task InsertAsync(AlumniRecord record, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (record.Key == Guid.Empty) { record.Key = Guid.NewGuid(); }
        record.CreatedAt = record.UpdatedAt = clock.UtcNow;
        using var s = scopeFactory();
        await s.Database.InsertAsync(record);
        s.Complete();
    }

    public async Task UpdateAsync(AlumniRecord record, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        record.UpdatedAt = clock.UtcNow;
        using var s = scopeFactory();
        await s.Database.UpdateAsync(record);
        s.Complete();
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        using var s = scopeFactory();
        // NPoco's IAsyncDatabase.DeleteAsync requires the poco; a raw DELETE
        // by id avoids the extra round-trip a fetch-then-delete would add.
        await s.Database.ExecuteAsync("DELETE FROM hdAlumni WHERE Id = @0", id);
        s.Complete();
    }

    public async Task<IReadOnlyList<AlumniRecord>> ListByStatusAsync(AlumniStatus status, int pageIndex, int pageSize, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        using var s = scopeFactory();
        var page = await s.Database.PageAsync<AlumniRecord>(
            pageIndex + 1, pageSize,
            "WHERE Status = @0 ORDER BY CreatedAt",
            (byte)status);
        s.Complete();
        return page.Items;
    }

    public async Task<IReadOnlyList<Guid>> GetTagKeysAsync(int alumniId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        using var s = scopeFactory();
        var rows = await s.Database.FetchAsync<Guid>(
            "SELECT TagKey FROM hdAlumniTag WHERE AlumniId = @0 ORDER BY CreatedAt",
            alumniId);
        s.Complete();
        return rows;
    }

    public Task ReplaceTagsAsync(int alumniId, IEnumerable<Guid> tagKeys, CancellationToken ct = default)
        => ReplaceJoinRowsAsync(alumniId, tagKeys, "hdAlumniTag", "TagKey", ct);

    public async Task<IReadOnlyList<Guid>> GetHistoricalTeamKeysAsync(int alumniId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        using var s = scopeFactory();
        var rows = await s.Database.FetchAsync<Guid>(
            "SELECT TeamKey FROM hdAlumniHistoricalTeam WHERE AlumniId = @0 ORDER BY CreatedAt",
            alumniId);
        s.Complete();
        return rows;
    }

    public Task ReplaceHistoricalTeamsAsync(int alumniId, IEnumerable<Guid> teamKeys, CancellationToken ct = default)
        => ReplaceJoinRowsAsync(alumniId, teamKeys, "hdAlumniHistoricalTeam", "TeamKey", ct);

    public async Task<IReadOnlyDictionary<Guid, int>> CountActiveByTeamKeysAsync(IEnumerable<Guid> teamKeys, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var distinctKeys = teamKeys.Where(k => k != Guid.Empty).Distinct().ToList();
        if (distinctKeys.Count == 0)
        {
            return new Dictionary<Guid, int>();
        }

        var sql = new NPoco.Sql(
            @"SELECT ht.TeamKey AS TeamKey, COUNT(1) AS [Count]
              FROM hdAlumniHistoricalTeam ht
              INNER JOIN hdAlumni a ON a.Id = ht.AlumniId
              WHERE a.Status = @0",
            (byte)AlumniStatus.Active);
        sql.Append("AND ht.TeamKey IN (@keys)", new { keys = distinctKeys });
        sql.Append("GROUP BY ht.TeamKey");

        using var s = scopeFactory();
        var rows = await s.Database.FetchAsync<TeamCountRow>(sql);
        s.Complete();

        var byKey = rows.ToDictionary(r => r.TeamKey, r => r.Count);
        var result = new Dictionary<Guid, int>(distinctKeys.Count);
        foreach (var k in distinctKeys)
        {
            result[k] = byKey.TryGetValue(k, out var c) ? c : 0;
        }
        return result;
    }

    private sealed record TeamCountRow
    {
        public Guid TeamKey { get; init; }
        public int Count { get; init; }
    }

    public async Task<PagedResult<AlumniRecord>> SearchDirectoryAsync(AlumniDirectoryFilter filter, int pageIndex, int pageSize, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        // Compose with NPoco's Sql builder so each Where() carries its own
        // parameters — no manual @N index counting, no risk of indices
        // shifting when a clause is added. Identifiers are constants from
        // this file; user-supplied values (search text, keys, paging)
        // bind through ADO.NET parameters via the Sql builder.
        var sql = new NPoco.Sql();
        sql.Where("[Status] = @0", (byte)AlumniStatus.Active);

        if (filter.TagKeys is { Length: > 0 })
        {
            // "any of" semantics. NPoco expands the Guid[] into a
            // comma-separated parameter list inside the IN (@0).
            sql.Where(
                "EXISTS (SELECT 1 FROM hdAlumniTag t WHERE t.AlumniId = hdAlumni.Id AND t.TagKey IN (@tags))",
                new { tags = filter.TagKeys });
        }

        if (filter.TeamKey.HasValue)
        {
            sql.Where(
                "EXISTS (SELECT 1 FROM hdAlumniHistoricalTeam ht WHERE ht.AlumniId = hdAlumni.Id AND ht.TeamKey = @0)",
                filter.TeamKey.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // Separate column LIKEs — portable across SQL Server / SQLite.
            // Trade-off: a search for "Alice Smith" won't match if it
            // spans two columns. Same semantics as ListPagedAsync.
            var like = $"%{filter.Search.Trim()}%";
            sql.Where("(FirstName LIKE @0 OR LastName LIKE @0 OR LastPosition LIKE @0)", like);
        }

        sql.OrderBy("LastName, FirstName, Id");

        using var s = scopeFactory();
        // NPoco builds count + paged-fetch internally from this Sql and
        // picks the correct dialect (OFFSET/FETCH on SQL Server, LIMIT/
        // OFFSET on SQLite). The leading SELECT * FROM hdAlumni is
        // inferred from AlumniRecord's [TableName] attribute.
        var page = await s.Database.PageAsync<AlumniRecord>(pageIndex + 1, pageSize, sql);
        s.Complete();

        return new PagedResult<AlumniRecord>(page.Items, page.TotalItems, pageIndex, pageSize);
    }

    /// <summary>
    /// Shared "delete-then-insert" helper for the join tables. Both tables
    /// are symmetric (AlumniId + a key column + CreatedAt), so the only
    /// thing that differs is the table and column name.
    /// </summary>
    private async Task ReplaceJoinRowsAsync(int alumniId, IEnumerable<Guid> keys, string table, string keyColumn, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var distinct = keys.Where(k => k != Guid.Empty).Distinct().ToList();

        using var s = scopeFactory();
        await s.Database.ExecuteAsync($"DELETE FROM {table} WHERE AlumniId = @0", alumniId);

        if (distinct.Count > 0)
        {
            var now = clock.UtcNow;
            foreach (var key in distinct)
            {
                // Cancellation between rows still leaves an atomically-consistent
                // result via the surrounding scope (commit happens only on Complete
                // below). Worth checking explicitly so a cancelled write can stop
                // before issuing every remaining insert.
                ct.ThrowIfCancellationRequested();
                await s.Database.ExecuteAsync(
                    $"INSERT INTO {table} (AlumniId, {keyColumn}, CreatedAt) VALUES (@0, @1, @2)",
                    alumniId, key, now);
            }
        }

        s.Complete();
    }
}

/// <summary>
/// Disposable wrapper that pairs an <see cref="IDatabase"/> with the lifetime
/// hook that commits / disposes the underlying Umbraco scope. Each DAL call
/// opens one of these and disposes it when the call returns.
/// </summary>
public sealed class AlumniDbScope : IDisposable
{
    private readonly Action commit;
    private readonly IDisposable owner;
    private bool completed;

    public AlumniDbScope(IDatabase database, Action commit, IDisposable owner)
    {
        Database = database;
        this.commit = commit;
        this.owner = owner;
    }

    public IDatabase Database { get; }

    public void Complete()
    {
        if (!completed)
        {
            commit();
            completed = true;
        }
    }

    public void Dispose() => owner.Dispose();
}
