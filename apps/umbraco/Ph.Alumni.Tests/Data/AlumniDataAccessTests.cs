using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Auth;
using Ph.Alumni.Data;
using Ph.Alumni.Tests.Helpers;

namespace Ph.Alumni.Tests.Data;

[TestClass]
public class AlumniDataAccessTests
{
    [TestMethod]
    public async Task Insert_ReadBackById()
    {
        using var fix = new SqliteAlumniTestFixture();
        var dal = new AlumniDataAccess(fix.CreateScope, new SystemClock());

        var record = new AlumniRecord { Email = "alice@ex.com", FirstName = "Alice", LastName = "Smith", Status = (byte)AlumniStatus.Active };
        await dal.InsertAsync(record);
        record.Id.Should().BeGreaterThan(0);

        var read = await dal.GetByIdAsync(record.Id);
        read.Should().NotBeNull();
        read!.Email.Should().Be("alice@ex.com");
    }

    [TestMethod]
    public async Task Insert_DuplicateEmail_Throws()
    {
        using var fix = new SqliteAlumniTestFixture();
        var dal = new AlumniDataAccess(fix.CreateScope, new SystemClock());

        await dal.InsertAsync(new AlumniRecord { Email = "dup@ex.com" });
        await Assert.ThrowsExactlyAsync<Microsoft.Data.Sqlite.SqliteException>(
            () => dal.InsertAsync(new AlumniRecord { Email = "dup@ex.com" }));
    }

    [TestMethod]
    public async Task GetByEmail_Existing_Returns()
    {
        using var fix = new SqliteAlumniTestFixture();
        var dal = new AlumniDataAccess(fix.CreateScope, new SystemClock());
        await dal.InsertAsync(new AlumniRecord { Email = "find@ex.com" });

        var read = await dal.GetByEmailAsync("find@ex.com");
        read.Should().NotBeNull();
        read!.Email.Should().Be("find@ex.com");
    }

    [TestMethod]
    public async Task ListPaged_ReturnsRequestedPage()
    {
        using var fix = new SqliteAlumniTestFixture();
        var dal = new AlumniDataAccess(fix.CreateScope, new SystemClock());
        for (var i = 0; i < 25; i++)
        {
            await dal.InsertAsync(new AlumniRecord { Email = $"user{i:D3}@ex.com", FirstName = $"User{i}" });
        }

        var page0 = await dal.ListPagedAsync(0, 10);
        page0.Count.Should().Be(10);
        page0[0].Email.Should().Be("user000@ex.com");

        var page2 = await dal.ListPagedAsync(2, 10);
        page2.Count.Should().Be(5);
    }

    [TestMethod]
    public async Task ListPaged_WithSearch_FiltersResults()
    {
        using var fix = new SqliteAlumniTestFixture();
        var dal = new AlumniDataAccess(fix.CreateScope, new SystemClock());
        await dal.InsertAsync(new AlumniRecord { Email = "alice@ex.com", FirstName = "Alice" });
        await dal.InsertAsync(new AlumniRecord { Email = "bob@ex.com", FirstName = "Bob" });

        var matches = await dal.ListPagedAsync(0, 10, "alice");
        matches.Count.Should().Be(1);
        matches[0].FirstName.Should().Be("Alice");
    }

    [TestMethod]
    public async Task GetByKey_Existing_Returns()
    {
        using var fix = new SqliteAlumniTestFixture();
        var dal = new AlumniDataAccess(fix.CreateScope, new SystemClock());
        var record = new AlumniRecord { Email = "key@ex.com" };
        await dal.InsertAsync(record);

        record.Key.Should().NotBe(Guid.Empty);
        var read = await dal.GetByKeyAsync(record.Key);
        read.Should().NotBeNull();
        read!.Email.Should().Be("key@ex.com");
    }

    [TestMethod]
    public async Task Update_PersistsChanges()
    {
        using var fix = new SqliteAlumniTestFixture();
        var dal = new AlumniDataAccess(fix.CreateScope, new SystemClock());
        var rec = new AlumniRecord { Email = "edit@ex.com", FirstName = "Old" };
        await dal.InsertAsync(rec);

        rec.FirstName = "New";
        await dal.UpdateAsync(rec);

        var read = await dal.GetByIdAsync(rec.Id);
        read!.FirstName.Should().Be("New");
    }
}
