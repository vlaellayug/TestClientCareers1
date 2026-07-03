using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Auth;
using Ph.Alumni.Data;
using Ph.Alumni.Services;

namespace Ph.Alumni.Tests.Services;

[TestClass]
public class AlumniAccessRequestServiceTests
{
    private const string SigningKey = "test-signing-key-must-be-at-least-32-chars-long-xxxx";

    private sealed class FakeDal : IAlumniDataAccess
    {
        public List<AlumniRecord> Rows { get; } = new();
        public List<int> Deleted { get; } = new();
        private int nextId = 1;

        public Task<AlumniRecord?> GetByEmailAsync(string email, CancellationToken ct = default)
            => Task.FromResult<AlumniRecord?>(Rows.FirstOrDefault(r => string.Equals(r.Email, email, StringComparison.OrdinalIgnoreCase)));

        public Task<AlumniRecord?> GetByKeyAsync(Guid key, CancellationToken ct = default)
            => Task.FromResult<AlumniRecord?>(Rows.FirstOrDefault(r => r.Key == key));

        public Task InsertAsync(AlumniRecord record, CancellationToken ct = default)
        {
            if (record.Key == Guid.Empty) record.Key = Guid.NewGuid();
            record.Id = nextId++;
            record.CreatedAt = record.UpdatedAt = DateTime.UtcNow;
            Rows.Add(record);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(AlumniRecord record, CancellationToken ct = default)
        {
            var idx = Rows.FindIndex(r => r.Id == record.Id);
            if (idx >= 0) Rows[idx] = record;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(int id, CancellationToken ct = default)
        {
            Deleted.Add(id);
            Rows.RemoveAll(r => r.Id == id);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AlumniRecord>> ListByStatusAsync(AlumniStatus status, int pageIndex, int pageSize, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<AlumniRecord>>(Rows.Where(r => r.StatusEnum == status).Skip(pageIndex * pageSize).Take(pageSize).ToList());

        public Task<AlumniRecord?> GetByIdAsync(int id, CancellationToken ct = default)
            => Task.FromResult<AlumniRecord?>(Rows.FirstOrDefault(r => r.Id == id));

        public Task<long> CountAsync(string? search = null, AlumniStatus? excludeStatus = null, CancellationToken ct = default) => Task.FromResult((long)Rows.Count);

        public Task<IReadOnlyList<AlumniRecord>> ListPagedAsync(int pageIndex, int pageSize, string? search = null, AlumniStatus? excludeStatus = null, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<AlumniRecord>>(Rows.Skip(pageIndex * pageSize).Take(pageSize).ToList());

        public Dictionary<int, List<Guid>> TagsByAlumniId { get; } = new();

        public Task<IReadOnlyList<Guid>> GetTagKeysAsync(int alumniId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Guid>>(
                TagsByAlumniId.TryGetValue(alumniId, out var list) ? list.ToList() : new List<Guid>());

        public Task ReplaceTagsAsync(int alumniId, IEnumerable<Guid> tagKeys, CancellationToken ct = default)
        {
            TagsByAlumniId[alumniId] = tagKeys.Where(k => k != Guid.Empty).Distinct().ToList();
            return Task.CompletedTask;
        }

        public Dictionary<int, List<Guid>> HistoricalTeamsByAlumniId { get; } = new();

        public Task<IReadOnlyList<Guid>> GetHistoricalTeamKeysAsync(int alumniId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Guid>>(
                HistoricalTeamsByAlumniId.TryGetValue(alumniId, out var list) ? list.ToList() : new List<Guid>());

        public Task ReplaceHistoricalTeamsAsync(int alumniId, IEnumerable<Guid> teamKeys, CancellationToken ct = default)
        {
            HistoricalTeamsByAlumniId[alumniId] = teamKeys.Where(k => k != Guid.Empty).Distinct().ToList();
            return Task.CompletedTask;
        }

        public Task<PagedResult<AlumniRecord>> SearchDirectoryAsync(AlumniDirectoryFilter filter, int pageIndex, int pageSize, CancellationToken ct = default)
        {
            // Minimal in-memory implementation — keeps these tests compiling.
            // Real search behaviour is covered by the SQLite integration tests.
            var items = Rows.Where(r => r.StatusEnum == AlumniStatus.Active).ToList();
            return Task.FromResult(new PagedResult<AlumniRecord>(items, items.Count, pageIndex, pageSize));
        }

        public Task<IReadOnlyDictionary<Guid, int>> CountActiveByTeamKeysAsync(IEnumerable<Guid> teamKeys, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private sealed class FakeEmailSender : IAlumniEmailSender
    {
        public List<AlumniRecord> SubmittedNotifications { get; } = new();
        public List<(AlumniRecord alumni, string token)> ActivationEmails { get; } = new();

        public Task SendAccessRequestSubmittedAsync(AlumniRecord request, CancellationToken ct = default)
        {
            SubmittedNotifications.Add(request);
            return Task.CompletedTask;
        }

        public Task SendActivationEmailAsync(AlumniRecord alumni, string activationToken, CancellationToken ct = default)
        {
            ActivationEmails.Add((alumni, activationToken));
            return Task.CompletedTask;
        }

        public Task SendPasswordResetEmailAsync(AlumniRecord alumni, string resetToken, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow { get; set; } = new DateTime(2026, 5, 9, 12, 0, 0, DateTimeKind.Utc);
    }

    private static (AlumniAccessRequestService svc, FakeDal dal, FakeEmailSender email, FixedClock clock, AlumniActivationTokenService tokens) Setup()
    {
        var clock = new FixedClock();
        var dal = new FakeDal();
        var sender = new FakeEmailSender();
        var settings = Options.Create(new AlumniAuthSettings
        {
            ActivationTokenSigningKey = SigningKey,
            ActivationTokenLifetime = TimeSpan.FromHours(24),
        });
        var tokens = new AlumniActivationTokenService(settings, clock);
        var svc = new AlumniAccessRequestService(dal, sender, tokens, clock, NullLogger<AlumniAccessRequestService>.Instance);
        return (svc, dal, sender, clock, tokens);
    }

    // ----- Submit -----

    [TestMethod]
    public async Task Submit_NewEmail_CreatesPendingRowAndSendsAdminNotification()
    {
        var (svc, dal, email, _, _) = Setup();

        var outcome = await svc.SubmitAsync(new AlumniAccessRequestSubmission(
            "alice@ex.com", "Alice", "Smith", "Senior Engineer", "Worked here 2019-2024."));

        outcome.Result.Should().Be(AlumniAccessRequestSubmitResult.Submitted);
        dal.Rows.Count.Should().Be(1);
        dal.Rows[0].Email.Should().Be("alice@ex.com");
        dal.Rows[0].StatusEnum.Should().Be(AlumniStatus.PendingApproval);
        email.SubmittedNotifications.Count.Should().Be(1);
    }

    [TestMethod]
    public async Task Submit_ExistingEmail_NoOpAndNoExtraNotification()
    {
        var (svc, dal, email, _, _) = Setup();
        await svc.SubmitAsync(new AlumniAccessRequestSubmission("alice@ex.com", null, null, null, null));

        var outcome = await svc.SubmitAsync(new AlumniAccessRequestSubmission("alice@ex.com", "different", null, null, null));

        outcome.Result.Should().Be(AlumniAccessRequestSubmitResult.AlreadyOnFile);
        dal.Rows.Count.Should().Be(1, "no second row inserted");
        email.SubmittedNotifications.Count.Should().Be(1, "no second notification sent");
    }

    [TestMethod]
    public async Task Submit_ExistingEmailIsCaseInsensitive()
    {
        var (svc, _, _, _, _) = Setup();
        await svc.SubmitAsync(new AlumniAccessRequestSubmission("alice@ex.com", null, null, null, null));

        var outcome = await svc.SubmitAsync(new AlumniAccessRequestSubmission("Alice@Ex.COM", null, null, null, null));

        outcome.Result.Should().Be(AlumniAccessRequestSubmitResult.AlreadyOnFile);
    }

    [TestMethod]
    public async Task Submit_EmptyEmail_InvalidInput()
    {
        var (svc, dal, _, _, _) = Setup();

        var outcome = await svc.SubmitAsync(new AlumniAccessRequestSubmission("", null, null, null, null));

        outcome.Result.Should().Be(AlumniAccessRequestSubmitResult.InvalidInput);
        dal.Rows.Should().BeEmpty();
    }

    [TestMethod]
    public async Task Submit_TrimsWhitespaceFromTextFields()
    {
        var (svc, dal, _, _, _) = Setup();

        await svc.SubmitAsync(new AlumniAccessRequestSubmission("  alice@ex.com  ", "  Alice  ", "  Smith  ", "  Lead  ", "  reason  "));

        var row = dal.Rows.Single();
        row.Email.Should().Be("alice@ex.com");
        row.FirstName.Should().Be("Alice");
        row.LastName.Should().Be("Smith");
        row.LastPosition.Should().Be("Lead");
        row.Reason.Should().Be("reason");
    }

    // ----- Approve -----

    [TestMethod]
    public async Task Approve_PendingRequest_FlipsStatusStampsAuditAndSendsActivationEmail()
    {
        var (svc, dal, email, clock, _) = Setup();
        await svc.SubmitAsync(new AlumniAccessRequestSubmission("alice@ex.com", "Alice", null, null, null));
        var row = dal.Rows.Single();

        var result = await svc.ApproveAsync(row.Key, approvingUserId: 42);

        result.Should().Be(AlumniAccessRequestActionResult.Success);
        row.StatusEnum.Should().Be(AlumniStatus.PendingActivation);
        row.ApprovedAt.Should().Be(clock.UtcNow);
        row.ApprovedByUserId.Should().Be(42);
        email.ActivationEmails.Count.Should().Be(1);
        email.ActivationEmails[0].alumni.Email.Should().Be("alice@ex.com");
        email.ActivationEmails[0].token.Should().NotBeNullOrEmpty();
    }

    [TestMethod]
    public async Task Approve_ActivationTokenIsAcceptedByTokenService()
    {
        var (svc, dal, email, _, tokens) = Setup();
        await svc.SubmitAsync(new AlumniAccessRequestSubmission("alice@ex.com", null, null, null, null));
        var row = dal.Rows.Single();

        await svc.ApproveAsync(row.Key, approvingUserId: 1);

        // Round-trip the issued token to confirm it's well-formed and signed by the same key.
        var payload = tokens.Validate(email.ActivationEmails.Single().token, "alice@ex.com");
        payload.AlumniKey.Should().Be(row.Key);
    }

    [TestMethod]
    public async Task Approve_UnknownKey_NotFound()
    {
        var (svc, _, email, _, _) = Setup();

        var result = await svc.ApproveAsync(Guid.NewGuid(), approvingUserId: 1);

        result.Should().Be(AlumniAccessRequestActionResult.NotFound);
        email.ActivationEmails.Should().BeEmpty();
    }

    [TestMethod]
    public async Task Approve_AlreadyActivatedRow_NotPending()
    {
        var (svc, dal, email, _, _) = Setup();
        await svc.SubmitAsync(new AlumniAccessRequestSubmission("alice@ex.com", null, null, null, null));
        var row = dal.Rows.Single();
        row.StatusEnum = AlumniStatus.Active;

        var result = await svc.ApproveAsync(row.Key, approvingUserId: 1);

        result.Should().Be(AlumniAccessRequestActionResult.NotPending);
        email.ActivationEmails.Should().BeEmpty();
    }

    // ----- Reject -----

    [TestMethod]
    public async Task Reject_PendingRequest_DeletesRow()
    {
        var (svc, dal, email, _, _) = Setup();
        await svc.SubmitAsync(new AlumniAccessRequestSubmission("alice@ex.com", null, null, null, null));
        var row = dal.Rows.Single();

        var result = await svc.RejectAsync(row.Key);

        result.Should().Be(AlumniAccessRequestActionResult.Success);
        dal.Rows.Should().BeEmpty();
        dal.Deleted.Should().Contain(row.Id);
        email.ActivationEmails.Should().BeEmpty("no activation email on rejection");
    }

    [TestMethod]
    public async Task Reject_NonPendingRow_NotPendingAndNotDeleted()
    {
        var (svc, dal, _, _, _) = Setup();
        await svc.SubmitAsync(new AlumniAccessRequestSubmission("alice@ex.com", null, null, null, null));
        var row = dal.Rows.Single();
        row.StatusEnum = AlumniStatus.Active;

        var result = await svc.RejectAsync(row.Key);

        result.Should().Be(AlumniAccessRequestActionResult.NotPending);
        dal.Rows.Should().Contain(row, "active alumni cannot be deleted via the reject path");
    }

    [TestMethod]
    public async Task Reject_UnknownKey_NotFound()
    {
        var (svc, _, _, _, _) = Setup();

        var result = await svc.RejectAsync(Guid.NewGuid());

        result.Should().Be(AlumniAccessRequestActionResult.NotFound);
    }

    // ----- ListPending -----

    [TestMethod]
    public async Task ListPending_ReturnsOnlyPendingApproval()
    {
        var (svc, dal, _, _, _) = Setup();
        await svc.SubmitAsync(new AlumniAccessRequestSubmission("a@ex.com", null, null, null, null));
        await svc.SubmitAsync(new AlumniAccessRequestSubmission("b@ex.com", null, null, null, null));
        await svc.SubmitAsync(new AlumniAccessRequestSubmission("c@ex.com", null, null, null, null));
        dal.Rows[1].StatusEnum = AlumniStatus.Active; // graduated to active — should not appear

        var pending = await svc.ListPendingAsync(0, 50);

        pending.Select(r => r.Email).Should().BeEquivalentTo(new[] { "a@ex.com", "c@ex.com" });
    }
}
