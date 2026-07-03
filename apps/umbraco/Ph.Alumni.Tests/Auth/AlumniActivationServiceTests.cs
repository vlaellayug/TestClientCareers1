using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Auth;
using Ph.Alumni.Data;

namespace Ph.Alumni.Tests.Auth;

[TestClass]
public class AlumniActivationServiceTests
{
    private const string SigningKey = "test-signing-key-must-be-at-least-32-chars-long-xxxx";
    private static readonly Guid SampleKey = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    private sealed class FakeDal : IAlumniDataAccess
    {
        private readonly Dictionary<Guid, AlumniRecord> byKey = new();
        public List<AlumniRecord> Updates { get; } = new();

        public void Add(AlumniRecord record) => byKey[record.Key] = record;

        public Task<AlumniRecord?> GetByKeyAsync(Guid key, CancellationToken ct = default)
            => Task.FromResult<AlumniRecord?>(byKey.TryGetValue(key, out var r) ? r : null);

        public Task UpdateAsync(AlumniRecord record, CancellationToken ct = default)
        {
            Updates.Add(record);
            byKey[record.Key] = record;
            return Task.CompletedTask;
        }

        public Task<AlumniRecord?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<AlumniRecord?> GetByEmailAsync(string email, CancellationToken ct = default) => throw new NotImplementedException();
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

    private static (AlumniActivationService svc, FakeDal dal, FixedClock clock, AlumniActivationTokenService tokens, AlumniRecord alumni)
        Setup(AlumniStatus status = AlumniStatus.PendingActivation)
    {
        var clock = new FixedClock();
        var dal = new FakeDal();
        var tokenSettings = Options.Create(new AlumniAuthSettings
        {
            ActivationTokenSigningKey = SigningKey,
            ActivationTokenLifetime = TimeSpan.FromHours(24),
        });
        var tokens = new AlumniActivationTokenService(tokenSettings, clock);
        var passwords = new AlumniPasswordService(new PasswordHasher<AlumniRecord>());

        var alumni = new AlumniRecord
        {
            Id = 1,
            Key = SampleKey,
            Email = "alice@ex.com",
            Status = (byte)status,
            Reason = "I worked here from 2019 to 2024.",
        };
        dal.Add(alumni);

        var svc = new AlumniActivationService(dal, tokens, passwords, clock, NullLogger<AlumniActivationService>.Instance);
        return (svc, dal, clock, tokens, alumni);
    }

    [TestMethod]
    public async Task Activate_HappyPath_FlipsStatusAndStoresHashAndClearsReason()
    {
        var (svc, dal, clock, tokens, alumni) = Setup();
        var token = tokens.Issue(alumni.Key, alumni.Email);

        var outcome = await svc.ActivateAsync("alice@ex.com", token, "S3curePw!");

        outcome.Result.Should().Be(AlumniActivationResult.Success);
        alumni.StatusEnum.Should().Be(AlumniStatus.Active);
        alumni.PasswordHash.Should().NotBeNullOrEmpty();
        alumni.FailedAttempts.Should().Be(0);
        alumni.Reason.Should().BeNull("operational purpose ends — reason cleared on activation");
        alumni.ApprovedAt.Should().Be(clock.UtcNow);
        dal.Updates.Count.Should().Be(1);
    }

    [TestMethod]
    public async Task Activate_InvalidToken_Rejected()
    {
        var (svc, _, _, _, _) = Setup();

        var outcome = await svc.ActivateAsync("alice@ex.com", "totally-bogus-token", "S3curePw!");

        outcome.Result.Should().Be(AlumniActivationResult.InvalidEmailOrToken);
    }

    [TestMethod]
    public async Task Activate_TokenForDifferentEmail_Rejected()
    {
        var (svc, _, _, tokens, _) = Setup();
        var token = tokens.Issue(SampleKey, "someone-else@ex.com");

        var outcome = await svc.ActivateAsync("alice@ex.com", token, "S3curePw!");

        outcome.Result.Should().Be(AlumniActivationResult.InvalidEmailOrToken);
    }

    [TestMethod]
    public async Task Activate_ExpiredToken_SurfacesAsTokenExpired()
    {
        var clock = new FixedClock();
        var dal = new FakeDal();
        var settings = Options.Create(new AlumniAuthSettings
        {
            ActivationTokenSigningKey = SigningKey,
            ActivationTokenLifetime = TimeSpan.FromMinutes(1),
        });
        var tokens = new AlumniActivationTokenService(settings, clock);
        var passwords = new AlumniPasswordService(new PasswordHasher<AlumniRecord>());
        dal.Add(new AlumniRecord { Id = 1, Key = SampleKey, Email = "alice@ex.com", Status = (byte)AlumniStatus.PendingActivation });

        var token = tokens.Issue(SampleKey, "alice@ex.com");
        clock.UtcNow = clock.UtcNow.AddMinutes(2);

        var svc = new AlumniActivationService(dal, tokens, passwords, clock, NullLogger<AlumniActivationService>.Instance);
        var outcome = await svc.ActivateAsync("alice@ex.com", token, "S3curePw!");

        outcome.Result.Should().Be(AlumniActivationResult.TokenExpired);
    }

    [TestMethod]
    public async Task Activate_AlreadyActive_RefusesToOverwritePassword()
    {
        var (svc, dal, _, tokens, alumni) = Setup(AlumniStatus.Active);
        alumni.PasswordHash = "preserved-hash";
        var token = tokens.Issue(alumni.Key, alumni.Email);

        var outcome = await svc.ActivateAsync("alice@ex.com", token, "DifferentPw!");

        outcome.Result.Should().Be(AlumniActivationResult.AlreadyActivated);
        alumni.PasswordHash.Should().Be("preserved-hash");
        dal.Updates.Should().BeEmpty();
    }

    [TestMethod]
    public async Task Activate_DisabledAccount_Refused()
    {
        var (svc, _, _, tokens, alumni) = Setup(AlumniStatus.Disabled);
        var token = tokens.Issue(alumni.Key, alumni.Email);

        var outcome = await svc.ActivateAsync("alice@ex.com", token, "S3curePw!");

        outcome.Result.Should().Be(AlumniActivationResult.AccountDisabled);
        alumni.StatusEnum.Should().Be(AlumniStatus.Disabled, "disabled accounts must not be re-activated by clicking an old link");
    }

    [TestMethod]
    public async Task Activate_PasswordTooShort_Refused()
    {
        var (svc, _, _, tokens, _) = Setup();
        var token = tokens.Issue(SampleKey, "alice@ex.com");

        var outcome = await svc.ActivateAsync("alice@ex.com", token, "short");

        outcome.Result.Should().Be(AlumniActivationResult.PasswordTooWeak);
    }

    [TestMethod]
    public async Task Activate_EmptyInputs_Rejected()
    {
        var (svc, _, _, _, _) = Setup();

        (await svc.ActivateAsync("", "tok", "S3curePw!")).Result.Should().Be(AlumniActivationResult.InvalidEmailOrToken);
        (await svc.ActivateAsync("a@b.c", "", "S3curePw!")).Result.Should().Be(AlumniActivationResult.InvalidEmailOrToken);
    }

    [TestMethod]
    public async Task Activate_UnknownAlumni_Rejected()
    {
        var (svc, _, _, tokens, _) = Setup();
        // Token signed for an alumni key the DAL doesn't have
        var token = tokens.Issue(Guid.Parse("99999999-9999-9999-9999-999999999999"), "ghost@ex.com");

        var outcome = await svc.ActivateAsync("ghost@ex.com", token, "S3curePw!");

        outcome.Result.Should().Be(AlumniActivationResult.InvalidEmailOrToken);
    }
}
