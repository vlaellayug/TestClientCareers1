using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Auth;

namespace Ph.Alumni.Tests.Auth;

[TestClass]
public class AlumniPasswordResetTokenServiceTests
{
    private const string ResetSigningKey = "reset-signing-key-must-be-at-least-32-chars-long-xx";
    private const string ActivationSigningKey = "activation-signing-key-must-be-at-least-32-chars-x";
    private const string SamplePasswordHash = "AQAAAAEAACcQAAAAEHASHbytes";
    private static readonly Guid SampleKey = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow { get; set; } = new DateTime(2026, 5, 8, 12, 0, 0, DateTimeKind.Utc);
    }

    private static (AlumniPasswordResetTokenService svc, FixedClock clock) MakeService(TimeSpan? lifetime = null)
    {
        var clock = new FixedClock();
        var settings = Options.Create(new AlumniAuthSettings
        {
            ActivationTokenSigningKey = ActivationSigningKey,
            PasswordResetTokenSigningKey = ResetSigningKey,
            PasswordResetTokenLifetime = lifetime ?? TimeSpan.FromHours(1),
        });
        return (new AlumniPasswordResetTokenService(settings, clock), clock);
    }

    [TestMethod]
    public void Issue_ProducesNonEmptyTokenWithResetVersionPrefix()
    {
        var (svc, _) = MakeService();
        var token = svc.Issue(SampleKey, "alice@ex.com", SamplePasswordHash);

        token.Should().NotBeNullOrEmpty();
        token.Should().StartWith("r1.", "reset tokens use the r1 version prefix to avoid being confused with activation tokens");
    }

    [TestMethod]
    public void Validate_RoundTripsFreshToken()
    {
        var (svc, _) = MakeService();
        var token = svc.Issue(SampleKey, "alice@ex.com", SamplePasswordHash);

        var payload = svc.Validate(token, "alice@ex.com", SamplePasswordHash);

        payload.AlumniKey.Should().Be(SampleKey);
        payload.Email.Should().Be("alice@ex.com");
    }

    [TestMethod]
    public void Validate_PasswordHashChange_InvalidatesToken()
    {
        var (svc, _) = MakeService();
        var token = svc.Issue(SampleKey, "alice@ex.com", SamplePasswordHash);

        // The PasswordHash is folded into the HMAC input, so changing it
        // invalidates every outstanding reset signature without needing a
        // separate security-stamp column.
        var ex = FluentActions.Invoking(() => svc.Validate(token, "alice@ex.com", "NEW-DIFFERENT-HASH"))
            .Should().Throw<AlumniPasswordResetTokenException>().Which;
        ex.Reason.Should().Be(AlumniPasswordResetTokenFailure.SignatureInvalid);
    }

    [TestMethod]
    public void Validate_ExpiredToken_Throws()
    {
        var (svc, clock) = MakeService(TimeSpan.FromMinutes(1));
        var token = svc.Issue(SampleKey, "alice@ex.com", SamplePasswordHash);
        clock.UtcNow = clock.UtcNow.AddMinutes(2);

        var ex = FluentActions.Invoking(() => svc.Validate(token, "alice@ex.com", SamplePasswordHash))
            .Should().Throw<AlumniPasswordResetTokenException>().Which;
        ex.Reason.Should().Be(AlumniPasswordResetTokenFailure.Expired);
    }

    [TestMethod]
    public void Validate_TokenIssuedForDifferentEmail_Throws()
    {
        var (svc, _) = MakeService();
        var token = svc.Issue(SampleKey, "alice@ex.com", SamplePasswordHash);

        var ex = FluentActions.Invoking(() => svc.Validate(token, "bob@ex.com", SamplePasswordHash))
            .Should().Throw<AlumniPasswordResetTokenException>().Which;
        ex.Reason.Should().Be(AlumniPasswordResetTokenFailure.EmailMismatch);
    }

    [TestMethod]
    public void Validate_ActivationTokenRejected()
    {
        // An activation token (v1 prefix, activation signing key, no
        // password-hash extra input) must not validate as a reset token.
        // Token-purpose confusion across the two flows is exactly what
        // the version prefix + separate signing key guard against.
        var clock = new FixedClock();
        var settings = Options.Create(new AlumniAuthSettings
        {
            ActivationTokenSigningKey = ActivationSigningKey,
            PasswordResetTokenSigningKey = ResetSigningKey,
            ActivationTokenLifetime = TimeSpan.FromHours(24),
            PasswordResetTokenLifetime = TimeSpan.FromHours(1),
        });
        var activation = new AlumniActivationTokenService(settings, clock);
        var reset = new AlumniPasswordResetTokenService(settings, clock);
        var activationToken = activation.Issue(SampleKey, "alice@ex.com");

        var ex = FluentActions.Invoking(() => reset.Validate(activationToken, "alice@ex.com", SamplePasswordHash))
            .Should().Throw<AlumniPasswordResetTokenException>().Which;
        ex.Reason.Should().Be(AlumniPasswordResetTokenFailure.Malformed);
    }

    [TestMethod]
    public void Validate_TamperedSignature_FailsSignatureCheck()
    {
        var (svc, _) = MakeService();
        var token = svc.Issue(SampleKey, "alice@ex.com", SamplePasswordHash);
        var tampered = token[..^2] + (token[^2] == 'a' ? 'b' : 'a') + token[^1];

        var ex = FluentActions.Invoking(() => svc.Validate(tampered, "alice@ex.com", SamplePasswordHash))
            .Should().Throw<AlumniPasswordResetTokenException>().Which;
        ex.Reason.Should().Be(AlumniPasswordResetTokenFailure.SignatureInvalid);
    }

    [TestMethod]
    public void Validate_MalformedToken_Throws()
    {
        var (svc, _) = MakeService();
        var ex = FluentActions.Invoking(() => svc.Validate("not-a-token", "alice@ex.com", SamplePasswordHash))
            .Should().Throw<AlumniPasswordResetTokenException>().Which;
        ex.Reason.Should().Be(AlumniPasswordResetTokenFailure.Malformed);
    }

    [TestMethod]
    public void Validate_EmptyToken_Throws()
    {
        var (svc, _) = MakeService();
        var ex = FluentActions.Invoking(() => svc.Validate(string.Empty, "alice@ex.com", SamplePasswordHash))
            .Should().Throw<AlumniPasswordResetTokenException>().Which;
        ex.Reason.Should().Be(AlumniPasswordResetTokenFailure.Malformed);
    }

    [TestMethod]
    public void Issue_EmptyAlumniKey_Throws()
    {
        var (svc, _) = MakeService();
        FluentActions.Invoking(() => svc.Issue(Guid.Empty, "alice@ex.com", SamplePasswordHash))
            .Should().Throw<ArgumentException>();
    }

    [TestMethod]
    public void Issue_EmptyEmail_Throws()
    {
        var (svc, _) = MakeService();
        FluentActions.Invoking(() => svc.Issue(SampleKey, string.Empty, SamplePasswordHash))
            .Should().Throw<ArgumentException>();
    }

    [TestMethod]
    public void Validate_EmptyPasswordHash_StillRoundTrips()
    {
        // A freshly-created alumni row may have no PasswordHash set
        // (e.g. PendingActivation), but our policy gates RequestReset on
        // status so that branch never actually issues. The token service
        // itself must still round-trip cleanly when the caller supplies
        // an empty hash on both ends.
        var (svc, _) = MakeService();
        var token = svc.Issue(SampleKey, "alice@ex.com", string.Empty);

        var payload = svc.Validate(token, "alice@ex.com", string.Empty);
        payload.AlumniKey.Should().Be(SampleKey);
    }
}
