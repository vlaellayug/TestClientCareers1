using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Bridge;
using Ph.Alumni.Data;

namespace Ph.Alumni.Tests.Bridge;

[TestClass]
public class AlumniMemberPrincipalTests
{
    private static AlumniRecord MakeAlumni() => new()
    {
        Id = 42,
        Key = Guid.Parse("11111111-2222-3333-4444-555555555555"),
        Email = "alice@ex.com",
        FirstName = "Alice",
        LastName = "Smith",
        Status = (byte)AlumniStatus.Active,
    };

    [TestMethod]
    public void BuildIdentity_UsesUmbracoMemberCookieScheme()
    {
        var identity = AlumniMemberPrincipal.BuildIdentity(MakeAlumni(), Array.Empty<string>());

        identity.AuthenticationType.Should().Be(IdentityConstants.ApplicationScheme);
        identity.IsAuthenticated.Should().BeTrue();
    }

    [TestMethod]
    public void BuildIdentity_EmitsRequiredClaims()
    {
        var identity = AlumniMemberPrincipal.BuildIdentity(MakeAlumni(), new[] { "engineering", "leaders" });

        // NameIdentifier is the negative member-space id (ToMemberId(42) == -42).
        identity.FindFirst(ClaimTypes.NameIdentifier)!.Value.Should().Be("-42");
        // Name falls back to FirstName when present.
        identity.FindFirst(ClaimTypes.Name)!.Value.Should().Be("Alice");
        identity.FindFirst(ClaimTypes.Email)!.Value.Should().Be("alice@ex.com");
        // sub carries the alumni Guid so cookie and bearer principals agree.
        identity.FindFirst("sub")!.Value.Should().Be("11111111-2222-3333-4444-555555555555");
    }

    [TestMethod]
    public void BuildIdentity_NameFallsBackToEmailWhenFirstNameBlank()
    {
        var alumni = MakeAlumni();
        alumni.FirstName = null;

        var identity = AlumniMemberPrincipal.BuildIdentity(alumni, Array.Empty<string>());

        identity.FindFirst(ClaimTypes.Name)!.Value.Should().Be("alice@ex.com");
    }

    [TestMethod]
    public void BuildIdentity_EmitsUmbrellaGroupPlusAdditionalGroupsAsRoles()
    {
        var identity = AlumniMemberPrincipal.BuildIdentity(MakeAlumni(), new[] { "engineering", "leaders" });

        var expected = new[] { AlumniMemberClaims.AlumniMembersGroupName, "engineering", "leaders" };
        identity.FindAll(ClaimTypes.Role).Select(c => c.Value).Should().BeEquivalentTo(expected);
    }

    [TestMethod]
    public void BuildIdentity_NullAdditionalGroups_StillEmitsUmbrellaGroup()
    {
        var identity = AlumniMemberPrincipal.BuildIdentity(MakeAlumni(), additionalGroupAliases: null);
        identity.FindAll(ClaimTypes.Role).Select(c => c.Value)
            .Should().Equal(new[] { AlumniMemberClaims.AlumniMembersGroupName });
    }

    [TestMethod]
    public void BuildIdentity_DedupesUmbrellaWhenCallerAlsoSuppliesIt()
    {
        var identity = AlumniMemberPrincipal.BuildIdentity(
            MakeAlumni(),
            new[] { AlumniMemberClaims.AlumniMembersGroupName.ToLowerInvariant(), "engineering" });

        identity.FindAll(ClaimTypes.Role).Select(c => c.Value)
            .Should().BeEquivalentTo(new[] { AlumniMemberClaims.AlumniMembersGroupName, "engineering" });
    }

    [TestMethod]
    public void BuildIdentity_SkipsBlankAdditionalGroupAliases()
    {
        var identity = AlumniMemberPrincipal.BuildIdentity(MakeAlumni(), new[] { "", "  ", "ok" });
        identity.FindAll(ClaimTypes.Role).Select(c => c.Value)
            .Should().BeEquivalentTo(new[] { AlumniMemberClaims.AlumniMembersGroupName, "ok" });
    }

    [TestMethod]
    public void IsAlumniIdentity_FalseForNullOrUnauthenticated()
    {
        AlumniMemberPrincipal.IsAlumniIdentity(null).Should().BeFalse();
        AlumniMemberPrincipal.IsAlumniIdentity(new ClaimsIdentity()).Should().BeFalse();
    }

    [TestMethod]
    public void IsAlumniIdentity_FalseForRegularMemberCookie()
    {
        // Authenticated, but NameIdentifier is a positive int (real Umbraco member id-space).
        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.Name, "real-member"),
                new Claim(ClaimTypes.NameIdentifier, "123"),
            },
            authenticationType: IdentityConstants.ApplicationScheme);

        AlumniMemberPrincipal.IsAlumniIdentity(identity).Should().BeFalse();
    }

    [TestMethod]
    public void IsAlumniIdentity_TrueForAlumniIdentity()
    {
        var identity = AlumniMemberPrincipal.BuildIdentity(MakeAlumni(), Array.Empty<string>());
        AlumniMemberPrincipal.IsAlumniIdentity(identity).Should().BeTrue();
    }

    [TestMethod]
    public void TryBuildMemberIdentityUser_ReturnsNullForNonAlumni()
    {
        AlumniMemberPrincipal.TryBuildMemberIdentityUser(null).Should().BeNull();
        AlumniMemberPrincipal.TryBuildMemberIdentityUser(new ClaimsIdentity()).Should().BeNull();
    }

    [TestMethod]
    public void TryBuildMemberIdentityUser_RoundTripsAlumniClaims()
    {
        var identity = AlumniMemberPrincipal.BuildIdentity(MakeAlumni(), new[] { "engineering" });

        var user = AlumniMemberPrincipal.TryBuildMemberIdentityUser(identity);

        user.Should().NotBeNull();
        // Id is the negative member-space id string (ToMemberId(42) == -42).
        user!.Id.Should().Be("-42");
        user.UserName.Should().Be("alice@ex.com");
        user.Email.Should().Be("alice@ex.com");
        user.MemberTypeAlias.Should().Be(AlumniMemberClaims.MemberTypeAlias);
        user.IsApproved.Should().BeTrue();
        // Key is recovered from the `sub` claim (alumni.Key).
        user.Key.Should().Be(Guid.Parse("11111111-2222-3333-4444-555555555555"));
    }

    [TestMethod]
    public void TryBuildMemberIdentityUser_ReturnsNullWhenSubClaimUnparseable()
    {
        // Build an otherwise-valid alumni identity, then swap the sub claim
        // for garbage. The projector must fail closed rather than emitting
        // a MemberIdentityUser with Key = Guid.Empty.
        var identity = AlumniMemberPrincipal.BuildIdentity(MakeAlumni(), Array.Empty<string>());
        var subClaim = identity.FindFirst("sub")!;
        identity.RemoveClaim(subClaim);
        identity.AddClaim(new Claim("sub", "not-a-guid"));

        AlumniMemberPrincipal.TryBuildMemberIdentityUser(identity).Should().BeNull();
    }

    [TestMethod]
    public void TryBuildMemberIdentityUser_ReturnsNullWhenIdMissing()
    {
        // Authenticated identity that has no NameIdentifier in the alumni id-space
        // (positive int = real member), so IsAlumniIdentity rejects it.
        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "99"),
                new Claim(ClaimTypes.Name, "alice@ex.com"),
            },
            authenticationType: IdentityConstants.ApplicationScheme);

        AlumniMemberPrincipal.TryBuildMemberIdentityUser(identity).Should().BeNull();
    }

    [TestMethod]
    public void ReadGroupAliases_ReturnsAllRoleClaimsFromAlumniIdentity()
    {
        // Roles are now the sole carrier of group membership (the former AlumniGroups
        // custom claim is gone). ReadGroupAliases returns every ClaimTypes.Role value
        // present on an alumni identity.
        var identity = AlumniMemberPrincipal.BuildIdentity(MakeAlumni(), new[] { "engineering", "leaders" });

        var aliases = AlumniMemberPrincipal.ReadGroupAliases(identity);

        aliases.Should().BeEquivalentTo(
            new[] { AlumniMemberClaims.AlumniMembersGroupName, "engineering", "leaders" });
    }

    [TestMethod]
    public void ReadGroupAliases_EmptyForNonAlumniIdentity()
    {
        AlumniMemberPrincipal.ReadGroupAliases(null).Should().BeEmpty();
        AlumniMemberPrincipal.ReadGroupAliases(new ClaimsIdentity()).Should().BeEmpty();
    }
}
