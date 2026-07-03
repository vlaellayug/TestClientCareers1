using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Auth;
using Ph.Alumni.Data;

namespace Ph.Alumni.Tests.Auth;

[TestClass]
public class AlumniLoginServiceTests
{
    private sealed class FakeDal : IAlumniDataAccess
    {
        private readonly Dictionary<string, AlumniRecord> byEmail = new(StringComparer.OrdinalIgnoreCase);
        public List<AlumniRecord> Updates { get; } = new();

        public void Add(AlumniRecord record) => byEmail[record.Email] = record;

        public Task<AlumniRecord?> GetByEmailAsync(string email, CancellationToken ct = default)
            => Task.FromResult<AlumniRecord?>(byEmail.TryGetValue(email, out var r) ? r : null);

        public Task UpdateAsync(AlumniRecord record, CancellationToken ct = default)
        {
            Updates.Add(record);
            byEmail[record.Email] = record;
            return Task.CompletedTask;
        }

        public Task<AlumniRecord?> GetByIdAsync(int id, CancellationToken ct = default)
            => Task.FromResult<AlumniRecord?>(byEmail.Values.FirstOrDefault(x => x.Id == id));
        public Task<AlumniRecord?> GetByKeyAsync(Guid key, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<long> CountAsync(string? search = null, AlumniStatus? excludeStatus = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<AlumniRecord>> ListPagedAsync(int pageIndex, int pageSize, string? search = null, AlumniStatus? excludeStatus = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task InsertAsync(AlumniRecord record, CancellationToken ct = default) => throw new NotImplementedException();
        public Task DeleteAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<AlumniRecord>> ListByStatusAsync(AlumniStatus status, int pageIndex, int pageSize, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Guid>> GetTagKeysAsync(int alumniId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task ReplaceTagsAsync(int alumniId, IEnumerable<Guid> tagKeys, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Guid>> GetHistoricalTeamKeysAsync(int alumniId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task ReplaceHistoricalTeamsAsync(int alumniId, IEnumerable<Guid> teamKeys, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyDictionary<Guid, int>> CountActiveByTeamKeysAsync(IEnumerable<Guid> teamKeys, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PagedResult<AlumniRecord>> SearchDirectoryAsync(AlumniDirectoryFilter filter, int pageIndex, int pageSize, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow { get; set; } = new DateTime(2026, 5, 8, 12, 0, 0, DateTimeKind.Utc);
    }

    private static (AlumniLoginService svc, FakeDal dal, FixedClock clock, AlumniRecord alumni)
        Setup(string password, AlumniStatus status = AlumniStatus.Active, int failedAttempts = 0, int lockoutThreshold = 10)
    {
        var clock = new FixedClock();
        var dal = new FakeDal();
        var passwordSvc = new AlumniPasswordService(new PasswordHasher<AlumniRecord>());

        var alumni = new AlumniRecord
        {
            Id = 1,
            Key = Guid.NewGuid(),
            Email = "alice@ex.com",
            Status = (byte)status,
            FailedAttempts = failedAttempts,
        };
        alumni.PasswordHash = passwordSvc.Hash(alumni, password);
        dal.Add(alumni);

        var settings = Options.Create(new AlumniAuthSettings
        {
            ActivationTokenSigningKey = new string('x', 64),
            FailedAttemptLockoutThreshold = lockoutThreshold,
        });

        var svc = new AlumniLoginService(dal, passwordSvc, clock, settings, NullLogger<AlumniLoginService>.Instance);
        return (svc, dal, clock, alumni);
    }

    [TestMethod]
    public async Task Authenticate_CorrectPassword_Success()
    {
        var (svc, dal, clock, _) = Setup("hunter2");

        var outcome = await svc.AuthenticateAsync("alice@ex.com", "hunter2");

        outcome.Result.Should().Be(AlumniLoginResult.Success);
        outcome.Alumni.Should().NotBeNull();
        outcome.Alumni!.LastLoginAt.Should().Be(clock.UtcNow);
        outcome.Alumni.FailedAttempts.Should().Be(0);
        dal.Updates.Count.Should().Be(1, "successful login should persist last-login + reset counter");
    }

    [TestMethod]
    public async Task Authenticate_WrongPassword_InvalidCredentialsAndIncrementsFailedAttempts()
    {
        var (svc, dal, _, alumni) = Setup("hunter2");

        var outcome = await svc.AuthenticateAsync("alice@ex.com", "wrong");

        outcome.Result.Should().Be(AlumniLoginResult.InvalidCredentials);
        outcome.Alumni.Should().BeNull();
        alumni.FailedAttempts.Should().Be(1);
        dal.Updates.Count.Should().Be(1);
    }

    [TestMethod]
    public async Task Authenticate_UnknownEmail_InvalidCredentialsAntiEnumeration()
    {
        var (svc, dal, _, _) = Setup("hunter2");

        var outcome = await svc.AuthenticateAsync("nobody@ex.com", "anything");

        outcome.Result.Should().Be(AlumniLoginResult.InvalidCredentials);
        outcome.Alumni.Should().BeNull();
        dal.Updates.Should().BeEmpty("unknown emails must not produce DB writes (timing or enumeration leak)");
    }

    [TestMethod]
    public async Task Authenticate_FailedAttemptCrossesThreshold_LocksOut()
    {
        var (svc, dal, _, alumni) = Setup("hunter2", failedAttempts: 9, lockoutThreshold: 10);

        var outcome = await svc.AuthenticateAsync("alice@ex.com", "wrong");

        outcome.Result.Should().Be(AlumniLoginResult.InvalidCredentials);
        alumni.FailedAttempts.Should().Be(10);
        alumni.StatusEnum.Should().Be(AlumniStatus.LockedOut);
    }

    [TestMethod]
    public async Task Authenticate_AlreadyLockedOut_ReturnsLockedOut()
    {
        var (svc, dal, _, _) = Setup("hunter2", status: AlumniStatus.LockedOut);

        var outcome = await svc.AuthenticateAsync("alice@ex.com", "hunter2");

        outcome.Result.Should().Be(AlumniLoginResult.LockedOut);
        outcome.Status.Should().Be(AlumniStatus.LockedOut);
        dal.Updates.Should().BeEmpty("locked-out check happens before password verify; no extra DB writes");
    }

    [TestMethod]
    public async Task Authenticate_PendingActivation_AccountNotActive()
    {
        var (svc, _, _, _) = Setup("hunter2", status: AlumniStatus.PendingActivation);

        var outcome = await svc.AuthenticateAsync("alice@ex.com", "hunter2");

        outcome.Result.Should().Be(AlumniLoginResult.AccountNotActive);
        outcome.Status.Should().Be(AlumniStatus.PendingActivation);
    }

    [TestMethod]
    public async Task Authenticate_DisabledAccount_AccountNotActive()
    {
        var (svc, _, _, _) = Setup("hunter2", status: AlumniStatus.Disabled);

        var outcome = await svc.AuthenticateAsync("alice@ex.com", "hunter2");

        outcome.Result.Should().Be(AlumniLoginResult.AccountNotActive);
    }

    [TestMethod]
    public async Task Authenticate_LockoutDisabled_NeverLocksOut()
    {
        var (svc, _, _, alumni) = Setup("hunter2", failedAttempts: 99, lockoutThreshold: 0);

        var outcome = await svc.AuthenticateAsync("alice@ex.com", "wrong");

        outcome.Result.Should().Be(AlumniLoginResult.InvalidCredentials);
        alumni.FailedAttempts.Should().Be(100);
        alumni.StatusEnum.Should().Be(AlumniStatus.Active, "threshold = 0 disables auto-lockout");
    }

    [TestMethod]
    public async Task Authenticate_EmptyEmailOrPassword_InvalidCredentialsWithoutDbHit()
    {
        var (svc, dal, _, _) = Setup("hunter2");

        (await svc.AuthenticateAsync("", "hunter2")).Result.Should().Be(AlumniLoginResult.InvalidCredentials);
        (await svc.AuthenticateAsync("alice@ex.com", "")).Result.Should().Be(AlumniLoginResult.InvalidCredentials);
        dal.Updates.Should().BeEmpty();
    }

    [TestMethod]
    public async Task Authenticate_SuccessAfterFailures_ResetsFailedAttempts()
    {
        var (svc, _, _, alumni) = Setup("hunter2", failedAttempts: 5);

        var outcome = await svc.AuthenticateAsync("alice@ex.com", "hunter2");

        outcome.Result.Should().Be(AlumniLoginResult.Success);
        alumni.FailedAttempts.Should().Be(0);
    }
}
