using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Data;
using Ph.Alumni.Models;
using Ph.Alumni.Services;

namespace Ph.Alumni.Tests.Services;

/// <summary>
/// Covers <see cref="AlumniDirectoryService"/>: page-index / page-size
/// clamping and the AlumniRecord -> AlumniMemberSummaryDto mapping. The DAL
/// is faked so these tests stay pure — the real SQL is exercised by
/// <c>AlumniDataAccessTests</c>.
/// </summary>
[TestClass]
public class AlumniDirectoryServiceTests
{
    private sealed class FakeDal : IAlumniDataAccess
    {
        public AlumniDirectoryFilter? LastFilter { get; private set; }
        public int LastPageIndex { get; private set; }
        public int LastPageSize { get; private set; }
        public List<AlumniRecord> Rows { get; } = new();
        public long Total { get; set; }

        public Task<PagedResult<AlumniRecord>> SearchDirectoryAsync(AlumniDirectoryFilter filter, int pageIndex, int pageSize, CancellationToken ct = default)
        {
            LastFilter = filter;
            LastPageIndex = pageIndex;
            LastPageSize = pageSize;
            return Task.FromResult(new PagedResult<AlumniRecord>(Rows, Total == 0 ? Rows.Count : Total, pageIndex, pageSize));
        }

        // ----- unused -----
        public Task<AlumniRecord?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<AlumniRecord?> GetByKeyAsync(Guid key, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<AlumniRecord?> GetByEmailAsync(string email, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<long> CountAsync(string? search = null, AlumniStatus? excludeStatus = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<AlumniRecord>> ListPagedAsync(int pageIndex, int pageSize, string? search = null, AlumniStatus? excludeStatus = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task InsertAsync(AlumniRecord record, CancellationToken ct = default) => throw new NotImplementedException();
        public Task UpdateAsync(AlumniRecord record, CancellationToken ct = default) => throw new NotImplementedException();
        public Task DeleteAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<AlumniRecord>> ListByStatusAsync(AlumniStatus status, int pageIndex, int pageSize, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Guid>> GetTagKeysAsync(int alumniId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task ReplaceTagsAsync(int alumniId, IEnumerable<Guid> tagKeys, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Guid>> GetHistoricalTeamKeysAsync(int alumniId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task ReplaceHistoricalTeamsAsync(int alumniId, IEnumerable<Guid> teamKeys, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyDictionary<Guid, int>> CountActiveByTeamKeysAsync(IEnumerable<Guid> teamKeys, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private static (AlumniDirectoryService svc, FakeDal dal) Setup()
    {
        var dal = new FakeDal();
        return (new AlumniDirectoryService(dal), dal);
    }

    private static AlumniRecord MakeRow(string first, string last, string? position = null)
        => new()
        {
            Key = Guid.NewGuid(),
            FirstName = first,
            LastName = last,
            LastPosition = position,
        };

    [TestMethod]
    public async Task SearchAsync_MapsRecordToMemberSummary()
    {
        var (svc, dal) = Setup();
        var key = Guid.NewGuid();
        dal.Rows.Add(new AlumniRecord
        {
            Key = key,
            FirstName = "Alice",
            LastName = "Smith",
            LastPosition = "Senior Engineer",
            Email = "alice@ex.com", // intentionally not exposed on the wire
        });

        var page = await svc.SearchAsync(new AlumniDirectoryFilter(null, null, null), 0, 20);

        page.Items.Count.Should().Be(1);
        var dto = page.Items[0];
        dto.AlumniKey.Should().Be(key);
        dto.FirstName.Should().Be("Alice");
        dto.LastName.Should().Be("Smith");
        dto.LastPosition.Should().Be("Senior Engineer");
        // AlumniMemberSummaryDto has no Email property — confirms the
        // narrow shape the directory exposes.
        typeof(AlumniMemberSummaryDto).GetProperty("Email").Should().BeNull();
    }

    [TestMethod]
    public async Task SearchAsync_NegativePageIndex_ClampedToZero()
    {
        var (svc, dal) = Setup();

        await svc.SearchAsync(new AlumniDirectoryFilter(null, null, null), pageIndex: -3, pageSize: 20);

        dal.LastPageIndex.Should().Be(0);
    }

    [TestMethod]
    public async Task SearchAsync_ZeroOrNegativePageSize_DefaultsTo20()
    {
        var (svc, dal) = Setup();

        await svc.SearchAsync(new AlumniDirectoryFilter(null, null, null), pageIndex: 0, pageSize: 0);
        dal.LastPageSize.Should().Be(20);

        await svc.SearchAsync(new AlumniDirectoryFilter(null, null, null), pageIndex: 0, pageSize: -10);
        dal.LastPageSize.Should().Be(20);
    }

    [TestMethod]
    public async Task SearchAsync_PageSizeOverCap_TrimmedTo100()
    {
        var (svc, dal) = Setup();

        await svc.SearchAsync(new AlumniDirectoryFilter(null, null, null), pageIndex: 0, pageSize: 5000);

        dal.LastPageSize.Should().Be(100);
    }

    [TestMethod]
    public async Task SearchAsync_ValidPageSize_PassedThroughUnchanged()
    {
        var (svc, dal) = Setup();

        await svc.SearchAsync(new AlumniDirectoryFilter(null, null, null), pageIndex: 2, pageSize: 50);

        dal.LastPageIndex.Should().Be(2);
        dal.LastPageSize.Should().Be(50);
    }

    [TestMethod]
    public async Task SearchAsync_FilterPassedThroughToDal()
    {
        var (svc, dal) = Setup();
        var tagKey = Guid.NewGuid();
        var teamKey = Guid.NewGuid();

        await svc.SearchAsync(new AlumniDirectoryFilter("alice", new[] { tagKey }, teamKey), 0, 20);

        dal.LastFilter.Should().NotBeNull();
        dal.LastFilter!.Search.Should().Be("alice");
        dal.LastFilter.TagKeys.Should().Equal(new[] { tagKey });
        dal.LastFilter.TeamKey.Should().Be(teamKey);
    }

    [TestMethod]
    public async Task SearchAsync_EnvelopeShapePropagated()
    {
        var (svc, dal) = Setup();
        dal.Rows.Add(MakeRow("Alice", "Smith"));
        dal.Rows.Add(MakeRow("Bob", "Jones"));
        dal.Total = 47;

        var page = await svc.SearchAsync(new AlumniDirectoryFilter(null, null, null), pageIndex: 1, pageSize: 25);

        page.Items.Count.Should().Be(2);
        page.Total.Should().Be(47);
        page.PageIndex.Should().Be(1);
        page.PageSize.Should().Be(25);
    }
}
