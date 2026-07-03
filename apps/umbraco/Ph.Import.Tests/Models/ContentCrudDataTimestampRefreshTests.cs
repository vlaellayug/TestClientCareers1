using FluentAssertions;
using Ph.Import.Core.Models;

namespace Ph.Import.Tests.Models;

/// <summary>
/// Verifies the timestamp-refresh bucket on <see cref="ContentCrudData{T, N}"/>. This is the storage
/// for the issue-C fix: hash-stable jobs whose source timestamp has moved need a partial-merge write
/// to persist the new timestamp without rewriting the document or triggering a webhook.
/// </summary>
[TestClass]
public class ContentCrudDataTimestampRefreshTests
{
    [TestMethod]
    public void JobsToRefreshTimestamp_DefaultsToEmpty()
    {
        var crud = new ContentCrudData<TestImportContent, TestNewContent>();

        crud.JobsToRefreshTimestamp.Should().NotBeNull();
        crud.JobsToRefreshTimestamp.Should().BeEmpty();
        crud.HasJobsToRefreshTimestamp.Should().BeFalse();
    }

    [TestMethod]
    public void HasJobsToRefreshTimestamp_FlipsTrueWhenEntryAdded()
    {
        var crud = new ContentCrudData<TestImportContent, TestNewContent>();
        crud.JobsToRefreshTimestamp.Add(new TimestampRefresh("a", new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero)));

        crud.HasJobsToRefreshTimestamp.Should().BeTrue();
        crud.JobsToRefreshTimestamp.Should().HaveCount(1);
    }

    [TestMethod]
    public void TimestampRefresh_RecordEquality_MatchesOnIdAndTimestamp()
    {
        // Records get value-equality for free, which the partial-merge dedup might rely on later.
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);
        var a = new TimestampRefresh("x", ts);
        var b = new TimestampRefresh("x", ts);
        var c = new TimestampRefresh("x", ts.AddHours(1));

        a.Should().Be(b);
        a.Should().NotBe(c);
    }
}
