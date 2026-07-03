using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Auth;
using Ph.Alumni.Data;
using Ph.Alumni.Tests.Helpers;

namespace Ph.Alumni.Tests.Data;

/// <summary>
/// Covers <see cref="AlumniDataAccess.SearchDirectoryAsync"/>: the conditional
/// joins (tag set + team), the free-text filter, the active-only restriction,
/// and the ordering. Runs against the SQLite fixture so we exercise the real
/// SQL rather than mocking around it.
/// </summary>
[TestClass]
public class AlumniDirectoryDataAccessTests
{
    private static readonly Guid EngineerTag = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid DesignerTag = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid MarketingTeam = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid EngineeringTeam = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private static async Task<(AlumniDataAccess dal, AlumniRecord alice, AlumniRecord bob, AlumniRecord carol, AlumniRecord disabled)>
        SeedAsync(SqliteAlumniTestFixture fix)
    {
        var dal = new AlumniDataAccess(fix.CreateScope, new SystemClock());

        var alice = new AlumniRecord { Email = "alice@ex.com", FirstName = "Alice", LastName = "Smith", LastPosition = "Senior Engineer", Status = (byte)AlumniStatus.Active };
        var bob = new AlumniRecord { Email = "bob@ex.com", FirstName = "Bob", LastName = "Jones", LastPosition = "Designer", Status = (byte)AlumniStatus.Active };
        var carol = new AlumniRecord { Email = "carol@ex.com", FirstName = "Carol", LastName = "Adams", LastPosition = "Marketing Lead", Status = (byte)AlumniStatus.Active };
        var disabled = new AlumniRecord { Email = "dave@ex.com", FirstName = "Dave", LastName = "Brown", LastPosition = "Engineer", Status = (byte)AlumniStatus.Disabled };

        await dal.InsertAsync(alice);
        await dal.InsertAsync(bob);
        await dal.InsertAsync(carol);
        await dal.InsertAsync(disabled);

        await dal.ReplaceTagsAsync(alice.Id, new[] { EngineerTag });
        await dal.ReplaceTagsAsync(bob.Id, new[] { DesignerTag });
        await dal.ReplaceTagsAsync(carol.Id, new[] { EngineerTag, DesignerTag });
        // disabled also has the tag, to prove the active-only filter strips it.
        await dal.ReplaceTagsAsync(disabled.Id, new[] { EngineerTag });

        await dal.ReplaceHistoricalTeamsAsync(alice.Id, new[] { EngineeringTeam });
        await dal.ReplaceHistoricalTeamsAsync(bob.Id, new[] { MarketingTeam });
        await dal.ReplaceHistoricalTeamsAsync(carol.Id, new[] { MarketingTeam, EngineeringTeam });

        return (dal, alice, bob, carol, disabled);
    }

    [TestMethod]
    public async Task NoFilters_ReturnsAllActiveOrderedByName()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, _, _, _, _) = await SeedAsync(fix);

        var page = await dal.SearchDirectoryAsync(new AlumniDirectoryFilter(null, null, null), pageIndex: 0, pageSize: 50);

        page.Total.Should().Be(3, "disabled alumni is excluded");
        page.Items.Select(r => r.FirstName).Should().Equal(new[] { "Carol", "Bob", "Alice" }, "ordered by LastName ascending");
    }

    [TestMethod]
    public async Task TeamFilter_ReturnsOnlyAlumniOnThatTeam()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, _, _, _, _) = await SeedAsync(fix);

        var page = await dal.SearchDirectoryAsync(new AlumniDirectoryFilter(null, null, MarketingTeam), 0, 50);

        page.Items.Select(r => r.FirstName).Should().BeEquivalentTo(new[] { "Carol", "Bob" });
    }

    [TestMethod]
    public async Task TagFilter_AnyOf_MatchesEitherTag()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, _, _, _, _) = await SeedAsync(fix);

        // Just DesignerTag → Bob + Carol
        var designer = await dal.SearchDirectoryAsync(new AlumniDirectoryFilter(null, new[] { DesignerTag }, null), 0, 50);
        designer.Items.Select(r => r.FirstName).Should().BeEquivalentTo(new[] { "Bob", "Carol" });

        // Both tags supplied → "any of" semantics, so Alice + Bob + Carol all match
        var both = await dal.SearchDirectoryAsync(new AlumniDirectoryFilter(null, new[] { DesignerTag, EngineerTag }, null), 0, 50);
        both.Items.Select(r => r.FirstName).Should().BeEquivalentTo(new[] { "Alice", "Bob", "Carol" });
    }

    [TestMethod]
    public async Task TagFilter_StripsDisabledAlumniEvenIfTagged()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, _, _, _, _) = await SeedAsync(fix);

        var page = await dal.SearchDirectoryAsync(new AlumniDirectoryFilter(null, new[] { EngineerTag }, null), 0, 50);

        page.Items.Select(r => r.FirstName).Should().NotContain("Dave", "disabled alumni filtered out");
    }

    [TestMethod]
    public async Task SearchFilter_MatchesFirstNameLastNameOrLastPosition()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, _, _, _, _) = await SeedAsync(fix);

        var byFirst = await dal.SearchDirectoryAsync(new AlumniDirectoryFilter("alice", null, null), 0, 50);
        byFirst.Items.Select(r => r.FirstName).Should().Equal(new[] { "Alice" });

        var byLast = await dal.SearchDirectoryAsync(new AlumniDirectoryFilter("smith", null, null), 0, 50);
        byLast.Items.Select(r => r.FirstName).Should().Equal(new[] { "Alice" });

        var byPosition = await dal.SearchDirectoryAsync(new AlumniDirectoryFilter("marketing", null, null), 0, 50);
        byPosition.Items.Select(r => r.FirstName).Should().Equal(new[] { "Carol" });
    }

    [TestMethod]
    public async Task CombinedFilters_AllApplied()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, _, _, _, _) = await SeedAsync(fix);

        // Team = Engineering AND tag = Designer → only Carol matches
        var page = await dal.SearchDirectoryAsync(new AlumniDirectoryFilter(null, new[] { DesignerTag }, EngineeringTeam), 0, 50);

        page.Items.Select(r => r.FirstName).Should().Equal(new[] { "Carol" });
    }

    [TestMethod]
    public async Task Pagination_RespectsPageIndexAndSize()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, _, _, _, _) = await SeedAsync(fix);

        var page0 = await dal.SearchDirectoryAsync(new AlumniDirectoryFilter(null, null, null), pageIndex: 0, pageSize: 2);
        page0.Items.Count.Should().Be(2);
        page0.Total.Should().Be(3);

        var page1 = await dal.SearchDirectoryAsync(new AlumniDirectoryFilter(null, null, null), pageIndex: 1, pageSize: 2);
        page1.Items.Count.Should().Be(1);
        page1.Total.Should().Be(3);
    }

    [TestMethod]
    public async Task ReplaceTags_ClearsExistingRowsBeforeInsert()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, alice, _, _, _) = await SeedAsync(fix);

        (await dal.GetTagKeysAsync(alice.Id)).Should().Contain(EngineerTag);

        await dal.ReplaceTagsAsync(alice.Id, new[] { DesignerTag });

        var after = await dal.GetTagKeysAsync(alice.Id);
        after.Should().Equal(new[] { DesignerTag });
    }

    [TestMethod]
    public async Task ReplaceHistoricalTeams_DedupesAndStripsEmptyGuids()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, alice, _, _, _) = await SeedAsync(fix);

        await dal.ReplaceHistoricalTeamsAsync(alice.Id, new[] { MarketingTeam, MarketingTeam, Guid.Empty, EngineeringTeam });

        var after = await dal.GetHistoricalTeamKeysAsync(alice.Id);
        after.Count.Should().Be(2);
        after.Should().Contain(MarketingTeam);
        after.Should().Contain(EngineeringTeam);
        after.Should().NotContain(Guid.Empty);
    }

    [TestMethod]
    public async Task CountActiveByTeamKeys_ReturnsCountsKeyedByTeam()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, _, _, _, _) = await SeedAsync(fix);

        var counts = await dal.CountActiveByTeamKeysAsync(new[] { MarketingTeam, EngineeringTeam });

        counts[MarketingTeam].Should().Be(2, "Bob + Carol on Marketing");
        counts[EngineeringTeam].Should().Be(2, "Alice + Carol on Engineering");
    }

    [TestMethod]
    public async Task CountActiveByTeamKeys_ExcludesDisabledAlumni()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, _, _, _, disabled) = await SeedAsync(fix);

        // Attach the disabled alumni to Marketing too.
        await dal.ReplaceHistoricalTeamsAsync(disabled.Id, new[] { MarketingTeam });

        var counts = await dal.CountActiveByTeamKeysAsync(new[] { MarketingTeam });

        counts[MarketingTeam].Should().Be(2, "disabled alumni does not count");
    }

    [TestMethod]
    public async Task CountActiveByTeamKeys_UnknownKey_ReturnsZeroEntry()
    {
        using var fix = new SqliteAlumniTestFixture();
        var (dal, _, _, _, _) = await SeedAsync(fix);
        var ghostTeam = Guid.Parse("99999999-9999-9999-9999-999999999999");

        var counts = await dal.CountActiveByTeamKeysAsync(new[] { ghostTeam });

        counts.ContainsKey(ghostTeam).Should().BeTrue("caller should see the requested key");
        counts[ghostTeam].Should().Be(0);
    }
}
