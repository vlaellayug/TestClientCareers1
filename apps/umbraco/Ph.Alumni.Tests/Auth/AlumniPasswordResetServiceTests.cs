using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Auth;
using Ph.Alumni.Data;
using Ph.Alumni.Services;

namespace Ph.Alumni.Tests.Auth;

[TestClass]
public class AlumniPasswordResetServiceTests
{
    private const string ActivationSigningKey = "activation-signing-key-must-be-at-least-32-chars-x";
    private const string ResetSigningKey = "reset-signing-key-must-be-at-least-32-chars-long-xx";
    private const string KnownPassword = "S3curePw!";
    private static readonly Guid SampleKey = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow { get; set; } = new DateTime(2026, 5, 8, 12, 0, 0, DateTimeKind.Utc);
    }

    private sealed class FakeDal : IAlumniDataAccess
    {
        private readonly Dictionary<Guid, AlumniRecord> byKey = new();
        private readonly Dictionary<string, AlumniRecord> byEmail = new(StringComparer.OrdinalIgnoreCase);
        public List<AlumniRecord> Updates { get; } = new();

        public void Add(AlumniRecord record)
        {
            byKey[record.Key] = record;
            byEmail[record.Email] = record;
        }

        public Task<AlumniRecord?> GetByKeyAsync(Guid key, CancellationToken ct = default)
            => Task.FromResult<AlumniRecord?>(byKey.TryGetValue(key, out var r) ? r : null);

        public Task<AlumniRecord?> GetByEmailAsync(string email, CancellationToken ct = default)
            => Task.FromResult<AlumniRecord?>(byEmail.TryGetValue(email, out var r) ? r : null);

        public Task UpdateAsync(AlumniRecord record, CancellationToken ct = default)
        {
            Updates.Add(record);
            byKey[record.Key] = record;
            byEmail[record.Email] = record;
            return Task.CompletedTask;
        }

        public Task<AlumniRecord?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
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

    private sealed class FakeEmailSender : IAlumniEmailSender
    {
        public List<(AlumniRecord alumni, string token)> ResetSends { get; } = new();
        public Func<AlumniRecord, string, Task>? OnSendReset { get; set; }

        public Task SendAccessRequestSubmittedAsync(AlumniRecord request, CancellationToken ct = default) => Task.CompletedTask;
        public Task SendActivationEmailAsync(AlumniRecord alumni, string activationToken, CancellationToken ct = default) => Task.CompletedTask;

        public Task SendPasswordResetEmailAsync(AlumniRecord alumni, string resetToken, CancellationToken ct = default)
        {
            ResetSends.Add((alumni, resetToken));
            return OnSendReset is null ? Task.CompletedTask : OnSendReset(alumni, resetToken);
        }
    }

    private sealed class RecordingRevoker : IAlumniTokenRevoker
    {
        public List<string> Subjects { get; } = new();

        public Task RevokeAllForSubjectAsync(string subject, CancellationToken ct = default)
        {
            Subjects.Add(subject);
            return Task.CompletedTask;
        }
    }

    private sealed class Harness
    {
        public required FakeDal Dal { get; init; }
        public required FixedClock Clock { get; init; }
        public required AlumniAuthSettings Settings { get; init; }
        public required AlumniPasswordResetTokenService Tokens { get; init; }
        public required AlumniPasswordService Passwords { get; init; }
        public required FakeEmailSender Email { get; init; }
        public required RecordingRevoker Revoker { get; init; }
        public required AlumniPasswordResetService Service { get; init; }
        public required AlumniRecord Alumni { get; init; }
    }

    private static Harness Setup(
        AlumniStatus status = AlumniStatus.Active,
        TimeSpan? cooldown = null,
        TimeSpan? resetLifetime = null,
        bool seedPassword = true)
    {
        var clock = new FixedClock();
        var dal = new FakeDal();
        var settings = new AlumniAuthSettings
        {
            ActivationTokenSigningKey = ActivationSigningKey,
            PasswordResetTokenSigningKey = ResetSigningKey,
            PasswordResetTokenLifetime = resetLifetime ?? TimeSpan.FromHours(1),
            PasswordResetRequestCooldown = cooldown ?? TimeSpan.FromSeconds(60),
        };
        var opts = Options.Create(settings);
        var tokens = new AlumniPasswordResetTokenService(opts, clock);
        var passwords = new AlumniPasswordService(new PasswordHasher<AlumniRecord>());
        var email = new FakeEmailSender();
        var revoker = new RecordingRevoker();

        var alumni = new AlumniRecord
        {
            Id = 1,
            Key = SampleKey,
            Email = "alice@ex.com",
            Status = (byte)status,
        };
        if (seedPassword)
        {
            alumni.PasswordHash = passwords.Hash(alumni, KnownPassword);
        }
        dal.Add(alumni);

        var svc = new AlumniPasswordResetService(
            dal, tokens, passwords, email, revoker, opts, clock,
            NullLogger<AlumniPasswordResetService>.Instance);

        return new Harness
        {
            Dal = dal,
            Clock = clock,
            Settings = settings,
            Tokens = tokens,
            Passwords = passwords,
            Email = email,
            Revoker = revoker,
            Service = svc,
            Alumni = alumni,
        };
    }

    // ----- RequestResetAsync -----

    [TestMethod]
    public async Task RequestReset_ActiveAlumni_SendsEmailAndStampsCooldown()
    {
        var h = Setup();

        var outcome = await h.Service.RequestResetAsync("alice@ex.com");

        outcome.Result.Should().Be(AlumniPasswordResetRequestResult.Accepted);
        h.Email.ResetSends.Should().HaveCount(1);
        h.Alumni.LastPasswordResetRequestedAt.Should().Be(h.Clock.UtcNow);
    }

    [TestMethod]
    public async Task RequestReset_LockedOutAlumni_StillSends()
    {
        var h = Setup(AlumniStatus.LockedOut);

        var outcome = await h.Service.RequestResetAsync("alice@ex.com");

        outcome.Result.Should().Be(AlumniPasswordResetRequestResult.Accepted);
        h.Email.ResetSends.Should().HaveCount(1, "locked-out alumni recover their access through password reset");
    }

    [TestMethod]
    public async Task RequestReset_UnknownEmail_AcceptedNoEmail()
    {
        var h = Setup();

        var outcome = await h.Service.RequestResetAsync("nobody@ex.com");

        outcome.Result.Should().Be(AlumniPasswordResetRequestResult.Accepted, "anti-enumeration");
        h.Email.ResetSends.Should().BeEmpty();
    }

    [TestMethod]
    [DataRow(AlumniStatus.PendingApproval)]
    [DataRow(AlumniStatus.PendingActivation)]
    [DataRow(AlumniStatus.Disabled)]
    public async Task RequestReset_NonResettableStatus_AcceptedNoEmail(AlumniStatus status)
    {
        var h = Setup(status);

        var outcome = await h.Service.RequestResetAsync("alice@ex.com");

        outcome.Result.Should().Be(AlumniPasswordResetRequestResult.Accepted, "anti-enumeration");
        h.Email.ResetSends.Should().BeEmpty();
    }

    [TestMethod]
    public async Task RequestReset_WithinCooldown_AcceptedNoEmail()
    {
        var h = Setup(cooldown: TimeSpan.FromSeconds(60));
        h.Alumni.LastPasswordResetRequestedAt = h.Clock.UtcNow.AddSeconds(-30);

        var outcome = await h.Service.RequestResetAsync("alice@ex.com");

        outcome.Result.Should().Be(AlumniPasswordResetRequestResult.Accepted);
        h.Email.ResetSends.Should().BeEmpty("cooldown still in force");
    }

    [TestMethod]
    public async Task RequestReset_AfterCooldown_SendsAgain()
    {
        var h = Setup(cooldown: TimeSpan.FromSeconds(60));
        h.Alumni.LastPasswordResetRequestedAt = h.Clock.UtcNow.AddMinutes(-2);

        var outcome = await h.Service.RequestResetAsync("alice@ex.com");

        outcome.Result.Should().Be(AlumniPasswordResetRequestResult.Accepted);
        h.Email.ResetSends.Should().HaveCount(1);
    }

    [TestMethod]
    public async Task RequestReset_BlankEmail_InvalidInput()
    {
        var h = Setup();
        var outcome = await h.Service.RequestResetAsync("");
        outcome.Result.Should().Be(AlumniPasswordResetRequestResult.InvalidInput);
    }

    [TestMethod]
    public async Task RequestReset_EmailSendFails_StillAccepted()
    {
        var h = Setup();
        h.Email.OnSendReset = (_, _) => throw new InvalidOperationException("SMTP down");

        var outcome = await h.Service.RequestResetAsync("alice@ex.com");

        outcome.Result.Should().Be(AlumniPasswordResetRequestResult.Accepted, "infrastructure failure must not leak via response");
        h.Alumni.LastPasswordResetRequestedAt.Should().Be(h.Clock.UtcNow, "cooldown stamped before send to bound abuse");
    }

    // ----- ValidateAsync -----

    [TestMethod]
    public async Task Validate_FreshToken_Success()
    {
        var h = Setup();
        var token = h.Tokens.Issue(h.Alumni.Key, h.Alumni.Email, h.Alumni.PasswordHash!);

        var outcome = await h.Service.ValidateAsync("alice@ex.com", token);

        outcome.Result.Should().Be(AlumniPasswordResetResult.Success);
        outcome.ExpiresAtUtc.Should().NotBeNull();
    }

    [TestMethod]
    public async Task Validate_ExpiredToken_SurfacesAsTokenExpired()
    {
        var h = Setup(resetLifetime: TimeSpan.FromMinutes(1));
        var token = h.Tokens.Issue(h.Alumni.Key, h.Alumni.Email, h.Alumni.PasswordHash!);
        h.Clock.UtcNow = h.Clock.UtcNow.AddMinutes(2);

        var outcome = await h.Service.ValidateAsync("alice@ex.com", token);

        outcome.Result.Should().Be(AlumniPasswordResetResult.TokenExpired);
    }

    [TestMethod]
    public async Task Validate_DisabledAccount_AccountNotResettable()
    {
        var h = Setup(AlumniStatus.Disabled);
        // The token can be issued from a previously-active state.
        var token = h.Tokens.Issue(h.Alumni.Key, h.Alumni.Email, h.Alumni.PasswordHash!);

        var outcome = await h.Service.ValidateAsync("alice@ex.com", token);

        outcome.Result.Should().Be(AlumniPasswordResetResult.AccountNotResettable);
    }

    [TestMethod]
    public async Task Validate_UnknownEmail_InvalidEmailOrToken()
    {
        var h = Setup();
        var token = h.Tokens.Issue(h.Alumni.Key, h.Alumni.Email, h.Alumni.PasswordHash!);

        var outcome = await h.Service.ValidateAsync("nobody@ex.com", token);

        outcome.Result.Should().Be(AlumniPasswordResetResult.InvalidEmailOrToken);
    }

    // ----- ResetPasswordAsync -----

    [TestMethod]
    public async Task ResetPassword_HappyPath_UpdatesHashAndRevokes()
    {
        var h = Setup();
        var oldHash = h.Alumni.PasswordHash;
        var token = h.Tokens.Issue(h.Alumni.Key, h.Alumni.Email, oldHash!);

        var outcome = await h.Service.ResetPasswordAsync("alice@ex.com", token, "NewPassw0rd!");

        outcome.Result.Should().Be(AlumniPasswordResetResult.Success);
        h.Alumni.PasswordHash.Should().NotBe(oldHash);
        h.Passwords.Verify(h.Alumni, "NewPassw0rd!").Should().BeTrue();
        h.Alumni.FailedAttempts.Should().Be(0);
        h.Alumni.LastPasswordResetRequestedAt.Should().BeNull("cooldown stamp cleared on successful reset");
        h.Revoker.Subjects.Should().ContainSingle().Which.Should().Be(h.Alumni.Key.ToString());
    }

    [TestMethod]
    public async Task ResetPassword_LockedOutAlumni_FlipsToActive()
    {
        var h = Setup(AlumniStatus.LockedOut);
        var token = h.Tokens.Issue(h.Alumni.Key, h.Alumni.Email, h.Alumni.PasswordHash!);

        var outcome = await h.Service.ResetPasswordAsync("alice@ex.com", token, "NewPassw0rd!");

        outcome.Result.Should().Be(AlumniPasswordResetResult.Success);
        h.Alumni.StatusEnum.Should().Be(AlumniStatus.Active, "successful reset is the user-friendly unlock path");
    }

    [TestMethod]
    public async Task ResetPassword_TokenReplay_AfterSuccessfulReset_Rejected()
    {
        var h = Setup();
        var token = h.Tokens.Issue(h.Alumni.Key, h.Alumni.Email, h.Alumni.PasswordHash!);

        await h.Service.ResetPasswordAsync("alice@ex.com", token, "NewPassw0rd!");

        // PasswordHash is folded into the HMAC input. After a successful
        // reset, the same token must no longer verify.
        var replay = await h.Service.ResetPasswordAsync("alice@ex.com", token, "AnotherPwd1!");
        replay.Result.Should().Be(AlumniPasswordResetResult.InvalidEmailOrToken);
    }

    [TestMethod]
    public async Task ResetPassword_ExpiredToken_TokenExpired()
    {
        var h = Setup(resetLifetime: TimeSpan.FromMinutes(1));
        var token = h.Tokens.Issue(h.Alumni.Key, h.Alumni.Email, h.Alumni.PasswordHash!);
        h.Clock.UtcNow = h.Clock.UtcNow.AddMinutes(2);

        var outcome = await h.Service.ResetPasswordAsync("alice@ex.com", token, "NewPassw0rd!");

        outcome.Result.Should().Be(AlumniPasswordResetResult.TokenExpired);
        h.Revoker.Subjects.Should().BeEmpty();
    }

    [TestMethod]
    public async Task ResetPassword_WeakPassword_Rejected()
    {
        var h = Setup();
        var token = h.Tokens.Issue(h.Alumni.Key, h.Alumni.Email, h.Alumni.PasswordHash!);

        var outcome = await h.Service.ResetPasswordAsync("alice@ex.com", token, "short");

        outcome.Result.Should().Be(AlumniPasswordResetResult.PasswordTooWeak);
    }

    [TestMethod]
    public async Task ResetPassword_DisabledAlumni_AccountNotResettable()
    {
        var h = Setup(AlumniStatus.Disabled);
        var token = h.Tokens.Issue(h.Alumni.Key, h.Alumni.Email, h.Alumni.PasswordHash!);

        var outcome = await h.Service.ResetPasswordAsync("alice@ex.com", token, "NewPassw0rd!");

        outcome.Result.Should().Be(AlumniPasswordResetResult.AccountNotResettable);
    }

    // ----- ChangePasswordAsync -----

    [TestMethod]
    public async Task ChangePassword_HappyPath_UpdatesHashAndRevokes()
    {
        var h = Setup();

        var outcome = await h.Service.ChangePasswordAsync(h.Alumni.Key, KnownPassword, "NewPassw0rd!");

        outcome.Result.Should().Be(AlumniPasswordChangeResult.Success);
        h.Passwords.Verify(h.Alumni, "NewPassw0rd!").Should().BeTrue();
        h.Revoker.Subjects.Should().ContainSingle().Which.Should().Be(h.Alumni.Key.ToString());
    }

    [TestMethod]
    public async Task ChangePassword_WrongCurrent_Rejected()
    {
        var h = Setup();

        var outcome = await h.Service.ChangePasswordAsync(h.Alumni.Key, "wrong-current", "NewPassw0rd!");

        outcome.Result.Should().Be(AlumniPasswordChangeResult.InvalidCurrentPassword);
        h.Revoker.Subjects.Should().BeEmpty("no revoke when the change is rejected");
    }

    [TestMethod]
    public async Task ChangePassword_UnknownAlumni_NotFound()
    {
        var h = Setup();

        var outcome = await h.Service.ChangePasswordAsync(Guid.NewGuid(), KnownPassword, "NewPassw0rd!");

        outcome.Result.Should().Be(AlumniPasswordChangeResult.AlumniNotFound);
    }

    [TestMethod]
    public async Task ChangePassword_WeakNewPassword_Rejected()
    {
        var h = Setup();

        var outcome = await h.Service.ChangePasswordAsync(h.Alumni.Key, KnownPassword, "short");

        outcome.Result.Should().Be(AlumniPasswordChangeResult.PasswordTooWeak);
    }

    [TestMethod]
    public async Task ChangePassword_DisabledAlumni_NotResettable()
    {
        // Bearer would not normally be minted for a Disabled alumni, but
        // this is the belt-and-suspenders guard in the service itself.
        var h = Setup(AlumniStatus.Disabled);

        var outcome = await h.Service.ChangePasswordAsync(h.Alumni.Key, KnownPassword, "NewPassw0rd!");

        outcome.Result.Should().Be(AlumniPasswordChangeResult.AccountNotResettable);
    }
}
