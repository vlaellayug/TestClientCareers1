using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Auth;

namespace Ph.Alumni.Tests.Auth;

[TestClass]
public class AlumniActivationTokenServiceTests
{
    private const string SigningKey = "test-signing-key-must-be-at-least-32-chars-long-xxxx";
    private static readonly Guid SampleKey = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow { get; set; } = new DateTime(2026, 5, 8, 12, 0, 0, DateTimeKind.Utc);
    }

    private static (AlumniActivationTokenService svc, FixedClock clock) MakeService(TimeSpan? lifetime = null)
    {
        var clock = new FixedClock();
        var settings = Options.Create(new AlumniAuthSettings
        {
            ActivationTokenSigningKey = SigningKey,
            ActivationTokenLifetime = lifetime ?? TimeSpan.FromHours(24),
        });
        return (new AlumniActivationTokenService(settings, clock), clock);
    }

    [TestMethod]
    public void Issue_ProducesNonEmptyToken()
    {
        var (svc, _) = MakeService();
        var token = svc.Issue(SampleKey, "alice@ex.com");
        token.Should().NotBeNullOrEmpty();
        token.Should().Contain(".");
    }

    [TestMethod]
    public void Validate_RoundTripsFreshToken()
    {
        var (svc, _) = MakeService();
        var token = svc.Issue(SampleKey, "alice@ex.com");

        var payload = svc.Validate(token, "alice@ex.com");

        payload.AlumniKey.Should().Be(SampleKey);
        payload.Email.Should().Be("alice@ex.com");
    }

    [TestMethod]
    public void Validate_IsCaseInsensitiveOnEmail()
    {
        var (svc, _) = MakeService();
        var token = svc.Issue(SampleKey, "Alice@Ex.com");

        var payload = svc.Validate(token, "alice@ex.com");
        payload.Email.Should().Be("Alice@Ex.com");
    }

    [TestMethod]
    public void Validate_TokenIssuedForDifferentEmail_Throws()
    {
        var (svc, _) = MakeService();
        var token = svc.Issue(SampleKey, "alice@ex.com");

        var ex = FluentActions.Invoking(() => svc.Validate(token, "bob@ex.com"))
            .Should().Throw<AlumniActivationTokenException>().Which;
        ex.Reason.Should().Be(AlumniActivationTokenFailure.EmailMismatch);
    }

    [TestMethod]
    public void Validate_ExpiredToken_Throws()
    {
        var (svc, clock) = MakeService(TimeSpan.FromMinutes(1));
        var token = svc.Issue(SampleKey, "alice@ex.com");
        clock.UtcNow = clock.UtcNow.AddMinutes(2);

        var ex = FluentActions.Invoking(() => svc.Validate(token, "alice@ex.com"))
            .Should().Throw<AlumniActivationTokenException>().Which;
        ex.Reason.Should().Be(AlumniActivationTokenFailure.Expired);
    }

    [TestMethod]
    public void Validate_TamperedToken_FailsSignatureCheck()
    {
        var (svc, _) = MakeService();
        var token = svc.Issue(SampleKey, "alice@ex.com");
        // Flip the second-to-last char of the signature segment.
        var tampered = token[..^2] + (token[^2] == 'a' ? 'b' : 'a') + token[^1];

        var ex = FluentActions.Invoking(() => svc.Validate(tampered, "alice@ex.com"))
            .Should().Throw<AlumniActivationTokenException>().Which;
        ex.Reason.Should().Be(AlumniActivationTokenFailure.SignatureInvalid);
    }

    [TestMethod]
    public void Validate_MalformedToken_Throws()
    {
        var (svc, _) = MakeService();
        var ex = FluentActions.Invoking(() => svc.Validate("not-a-token", "alice@ex.com"))
            .Should().Throw<AlumniActivationTokenException>().Which;
        ex.Reason.Should().Be(AlumniActivationTokenFailure.Malformed);
    }

    [TestMethod]
    public void Validate_EmptyToken_Throws()
    {
        var (svc, _) = MakeService();
        var ex = FluentActions.Invoking(() => svc.Validate("", "alice@ex.com"))
            .Should().Throw<AlumniActivationTokenException>().Which;
        ex.Reason.Should().Be(AlumniActivationTokenFailure.Malformed);
    }

    [TestMethod]
    public void Validate_TokenSignedWithDifferentKey_FailsSignature()
    {
        var (svc1, _) = MakeService();
        var token = svc1.Issue(SampleKey, "alice@ex.com");

        // Different signing key
        var clock = new FixedClock();
        var settings = Options.Create(new AlumniAuthSettings
        {
            ActivationTokenSigningKey = "different-signing-key-xxxxxxxxxxxxxxxxxxxxxx",
        });
        var svc2 = new AlumniActivationTokenService(settings, clock);

        var ex = FluentActions.Invoking(() => svc2.Validate(token, "alice@ex.com"))
            .Should().Throw<AlumniActivationTokenException>().Which;
        ex.Reason.Should().Be(AlumniActivationTokenFailure.SignatureInvalid);
    }

    [TestMethod]
    public void Issue_EmptyAlumniKey_Throws()
    {
        var (svc, _) = MakeService();
        FluentActions.Invoking(() => svc.Issue(Guid.Empty, "alice@ex.com"))
            .Should().Throw<ArgumentException>();
    }

    [TestMethod]
    public void Issue_EmptyEmail_Throws()
    {
        var (svc, _) = MakeService();
        FluentActions.Invoking(() => svc.Issue(SampleKey, ""))
            .Should().Throw<ArgumentException>();
    }
}
