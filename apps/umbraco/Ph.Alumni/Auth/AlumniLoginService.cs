using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Alumni.Data;

namespace Ph.Alumni.Auth;

public sealed class AlumniLoginService : IAlumniLoginService
{
    private readonly IAlumniDataAccess dal;
    private readonly IAlumniPasswordService passwords;
    private readonly IClock clock;
    private readonly IOptions<AlumniAuthSettings> settings;
    private readonly ILogger<AlumniLoginService> logger;

    public AlumniLoginService(
        IAlumniDataAccess dal,
        IAlumniPasswordService passwords,
        IClock clock,
        IOptions<AlumniAuthSettings> settings,
        ILogger<AlumniLoginService> logger)
    {
        this.dal = dal;
        this.passwords = passwords;
        this.clock = clock;
        this.settings = settings;
        this.logger = logger;
    }

    public async Task<AlumniLoginOutcome> AuthenticateAsync(string email, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return new AlumniLoginOutcome(AlumniLoginResult.InvalidCredentials, null, null);
        }

        var alumni = await dal.GetByEmailAsync(email, ct);
        if (alumni is null)
        {
            // Anti-enumeration: same outcome shape as "wrong password".
            return new AlumniLoginOutcome(AlumniLoginResult.InvalidCredentials, null, null);
        }

        var status = alumni.StatusEnum;

        if (status == AlumniStatus.LockedOut)
        {
            return new AlumniLoginOutcome(AlumniLoginResult.LockedOut, null, status);
        }

        if (status != AlumniStatus.Active)
        {
            // Pending approval / pending activation / disabled all map here.
            return new AlumniLoginOutcome(AlumniLoginResult.AccountNotActive, null, status);
        }

        if (!passwords.Verify(alumni, password))
        {
            await OnFailedAttemptAsync(alumni, ct);
            return new AlumniLoginOutcome(AlumniLoginResult.InvalidCredentials, null, status);
        }

        // Success — reset counters, stamp last-login, persist.
        alumni.FailedAttempts = 0;
        alumni.LastLoginAt = clock.UtcNow;
        await dal.UpdateAsync(alumni, ct);

        return new AlumniLoginOutcome(AlumniLoginResult.Success, alumni, status);
    }

    private async Task OnFailedAttemptAsync(AlumniRecord alumni, CancellationToken ct)
    {
        var threshold = settings.Value.FailedAttemptLockoutThreshold;
        alumni.FailedAttempts += 1;

        if (threshold > 0 && alumni.FailedAttempts >= threshold)
        {
            alumni.StatusEnum = AlumniStatus.LockedOut;
            logger.LogWarning(
                "[AlumniAuth] Locking out alumni {AlumniId} after {Attempts} failed login attempts.",
                alumni.Id, alumni.FailedAttempts);
        }

        await dal.UpdateAsync(alumni, ct);
    }
}
