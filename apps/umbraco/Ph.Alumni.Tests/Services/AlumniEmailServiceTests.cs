using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Data;
using Ph.Alumni.Services;

namespace Ph.Alumni.Tests.Services;

/// <summary>
/// Covers the pure helpers inside <see cref="AlumniEmailService"/> — placeholder
/// substitution, activation-URL composition, and the token dictionary that
/// glues a row to its rendered email. The Umbraco-context + IMailService side
/// is intentionally not unit-tested; that's the smoke-test's job.
/// </summary>
[TestClass]
public class AlumniEmailServiceTests
{
    // ----- Substitute -----

    [TestMethod]
    public void Substitute_ReplacesAllKnownPlaceholders()
    {
        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["first_name"] = "Alice",
            ["email"] = "alice@ex.com",
        };

        var result = AlumniEmailService.Substitute("Hi {{first_name}} ({{email}})", tokens);

        result.Should().Be("Hi Alice (alice@ex.com)");
    }

    [TestMethod]
    public void Substitute_PlaceholderMatchIsCaseInsensitive()
    {
        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["first_name"] = "Alice",
        };

        var result = AlumniEmailService.Substitute("Hi {{First_Name}} / {{FIRST_NAME}} / {{first_name}}", tokens);

        result.Should().Be("Hi Alice / Alice / Alice");
    }

    [TestMethod]
    public void Substitute_UnknownPlaceholderLeftIntact()
    {
        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["first_name"] = "Alice",
        };

        var result = AlumniEmailService.Substitute("Hi {{first_name}}, link {{unknown}}", tokens);

        result.Should().Be("Hi Alice, link {{unknown}}");
    }

    [TestMethod]
    public void Substitute_EmptyTemplateReturnsEmpty()
    {
        var result = AlumniEmailService.Substitute(string.Empty, new Dictionary<string, string>());

        result.Should().Be(string.Empty);
    }

    // ----- ComposeActionUrl -----

    [TestMethod]
    public void ComposeActionUrl_AppendsQueryStringWithQuestionMark()
    {
        var url = AlumniEmailService.ComposeActionUrl(
            "https://localhost:3000/en/alumni", "alice@ex.com", "tok123");

        url.Should().Be("https://localhost:3000/en/alumni?email=alice%40ex.com&token=tok123");
    }

    [TestMethod]
    public void ComposeActionUrl_AppendsAmpersandWhenBaseUrlAlreadyHasQuery()
    {
        var url = AlumniEmailService.ComposeActionUrl(
            "https://localhost:3000/alumni?lang=en", "alice@ex.com", "tok123");

        url.Should().Be("https://localhost:3000/alumni?lang=en&email=alice%40ex.com&token=tok123");
    }

    [TestMethod]
    public void ComposeActionUrl_EscapesPlusAndAmpersandInEmail()
    {
        var url = AlumniEmailService.ComposeActionUrl(
            "https://x/y", "alice+test@ex.com", "tok&plus");

        url.Should().Contain("email=alice%2Btest%40ex.com");
        url.Should().Contain("token=tok%26plus");
    }

    // ----- BuildTokens -----

    [TestMethod]
    public void BuildTokens_PopulatesAllPlaceholdersFromAlumniRecord()
    {
        var record = new AlumniRecord
        {
            FirstName = "Alice",
            LastName = "Smith",
            Email = "alice@ex.com",
            LastPosition = "Senior Engineer",
            Reason = "Worked 2019-2024",
            CreatedAt = new DateTime(2026, 5, 11, 19, 30, 0, DateTimeKind.Utc),
        };

        var tokens = AlumniEmailService.BuildTokens(
            record,
            activationUrl: "https://x/activate?t=abc",
            resetUrl: "https://x/reset?t=def",
            reviewUrl: "https://cms.local/umbraco#/alumni/alumniAccessRequests/list",
            expiresAt: new DateTime(2026, 5, 12, 19, 30, 0, DateTimeKind.Utc));

        tokens["first_name"].Should().Be("Alice");
        tokens["last_name"].Should().Be("Smith");
        tokens["email"].Should().Be("alice@ex.com");
        tokens["last_position"].Should().Be("Senior Engineer");
        tokens["reason"].Should().Be("Worked 2019-2024");
        tokens["submitted_at"].Should().Be("May 11, 2026 7:30 PM UTC");
        tokens["activation_url"].Should().Be("https://x/activate?t=abc");
        tokens["reset_url"].Should().Be("https://x/reset?t=def");
        tokens["review_url"].Should().Be("https://cms.local/umbraco#/alumni/alumniAccessRequests/list");
        tokens["expires_at"].Should().Be("May 12, 2026 7:30 PM UTC");
    }

    [TestMethod]
    public void BuildTokens_NullStringFieldsBecomeEmpty()
    {
        var record = new AlumniRecord { Email = "a@b.com" };

        var tokens = AlumniEmailService.BuildTokens(record, activationUrl: null, resetUrl: null, reviewUrl: null, expiresAt: null);

        tokens["first_name"].Should().Be(string.Empty);
        tokens["last_name"].Should().Be(string.Empty);
        tokens["last_position"].Should().Be(string.Empty);
        tokens["reason"].Should().Be(string.Empty);
        tokens["submitted_at"].Should().Be(string.Empty, "no CreatedAt set");
        tokens["activation_url"].Should().Be(string.Empty);
        tokens["reset_url"].Should().Be(string.Empty);
        tokens["review_url"].Should().Be(string.Empty);
        tokens["expires_at"].Should().Be(string.Empty);
    }

    // ----- Default bodies + Substitute integration -----

    [TestMethod]
    public void DefaultAdminBody_RendersAllSubmittedFields()
    {
        var record = new AlumniRecord
        {
            FirstName = "Alice",
            LastName = "Smith",
            Email = "alice@ex.com",
            LastPosition = "Engineer",
            Reason = "Worked here",
            CreatedAt = new DateTime(2026, 5, 11, 19, 30, 0, DateTimeKind.Utc),
        };
        var tokens = AlumniEmailService.BuildTokens(
            record,
            activationUrl: null,
            resetUrl: null,
            reviewUrl: "https://cms.local/umbraco#/alumni/alumniAccessRequests/list",
            expiresAt: null);

        var body = AlumniEmailService.Substitute(AlumniEmailService.DefaultAdminBody(), tokens);

        body.Should().Contain("Alice Smith");
        body.Should().Contain("alice@ex.com");
        body.Should().Contain("Engineer");
        body.Should().Contain("Worked here");
        body.Should().Contain("May 11, 2026 7:30 PM UTC");
        body.Should().Contain("https://cms.local/umbraco#/alumni/alumniAccessRequests/list");
        body.Should().NotContain("{{");
    }

    [TestMethod]
    public void DefaultActivationBody_RendersGreetingAndActivationLink()
    {
        var record = new AlumniRecord { FirstName = "Alice", Email = "alice@ex.com" };
        var url = AlumniEmailService.ComposeActionUrl(
            "https://localhost:3000/en/alumni", record.Email, "tok123");
        var tokens = AlumniEmailService.BuildTokens(
            record,
            activationUrl: url,
            resetUrl: null,
            reviewUrl: null,
            expiresAt: new DateTime(2026, 5, 12, 19, 30, 0, DateTimeKind.Utc));

        var body = AlumniEmailService.Substitute(AlumniEmailService.DefaultActivationBody(), tokens);

        body.Should().Contain("Hi Alice,");
        body.Should().Contain(url);
        body.Should().Contain($"href=\"{url}\"");
        body.Should().Contain("May 12, 2026 7:30 PM UTC");
        body.Should().NotContain("{{");
    }

    [TestMethod]
    public void DefaultPasswordResetBody_RendersGreetingAndResetLink()
    {
        var record = new AlumniRecord { FirstName = "Alice", Email = "alice@ex.com" };
        var url = AlumniEmailService.ComposeActionUrl(
            "https://localhost:3000/en/alumni/reset", record.Email, "tokRESET");
        var tokens = AlumniEmailService.BuildTokens(
            record,
            activationUrl: null,
            resetUrl: url,
            reviewUrl: null,
            expiresAt: new DateTime(2026, 5, 11, 20, 30, 0, DateTimeKind.Utc));

        var body = AlumniEmailService.Substitute(AlumniEmailService.DefaultPasswordResetBody(), tokens);

        body.Should().Contain("Hi Alice,");
        body.Should().Contain(url);
        body.Should().Contain($"href=\"{url}\"");
        body.Should().Contain("May 11, 2026 8:30 PM UTC");
        body.Should().NotContain("{{");
    }
}
