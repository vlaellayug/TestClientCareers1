using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Auth;
using Ph.Alumni.Data;

namespace Ph.Alumni.Tests.Auth;

[TestClass]
public class AlumniPasswordServiceTests
{
    private static AlumniPasswordService MakeService()
        => new(new PasswordHasher<AlumniRecord>());

    private static AlumniRecord MakeAlumni() => new()
    {
        Id = 1,
        Email = "alice@ex.com",
    };

    [TestMethod]
    public void Hash_ReturnsNonEmptyHash()
    {
        var hash = MakeService().Hash(MakeAlumni(), "correct horse battery staple");
        hash.Should().NotBeNullOrEmpty();
    }

    [TestMethod]
    public void Hash_SamePasswordTwice_ProducesDifferentHashesBecauseOfSalt()
    {
        var svc = MakeService();
        var alumni = MakeAlumni();
        var first = svc.Hash(alumni, "samepw");
        var second = svc.Hash(alumni, "samepw");
        first.Should().NotBe(second);
    }

    [TestMethod]
    public void Verify_CorrectPassword_True()
    {
        var svc = MakeService();
        var alumni = MakeAlumni();
        alumni.PasswordHash = svc.Hash(alumni, "correct horse battery staple");

        svc.Verify(alumni, "correct horse battery staple").Should().BeTrue();
    }

    [TestMethod]
    public void Verify_WrongPassword_False()
    {
        var svc = MakeService();
        var alumni = MakeAlumni();
        alumni.PasswordHash = svc.Hash(alumni, "correct horse battery staple");

        svc.Verify(alumni, "wrong password").Should().BeFalse();
    }

    [TestMethod]
    public void Verify_AlumniWithNoStoredHash_False()
    {
        var alumni = MakeAlumni();
        alumni.PasswordHash = null;
        MakeService().Verify(alumni, "anything").Should().BeFalse();
    }

    [TestMethod]
    public void Verify_EmptyPlaintext_False()
    {
        var svc = MakeService();
        var alumni = MakeAlumni();
        alumni.PasswordHash = svc.Hash(alumni, "stored");

        svc.Verify(alumni, "").Should().BeFalse();
    }

    [TestMethod]
    public void Hash_NullPlaintext_Throws()
    {
        FluentActions.Invoking(() => MakeService().Hash(MakeAlumni(), ""))
            .Should().Throw<ArgumentException>();
    }
}
