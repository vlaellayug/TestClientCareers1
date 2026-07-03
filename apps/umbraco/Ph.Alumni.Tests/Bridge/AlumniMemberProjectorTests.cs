using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Bridge;

namespace Ph.Alumni.Tests.Bridge;

[TestClass]
public class AlumniMemberProjectorTests
{
    // The full AlumniRecord -> IMember projection exercises Umbraco's Member /
    // ContentBase ctor chain, which pulls extension methods off IMemberType
    // (e.g. ToSimple()) — those can't be mocked cheaply. We cover that path
    // through manual back-office verification instead. The unit tests below
    // pin the pure-logic concerns: id-space mapping and null-input behaviour.

    [TestMethod]
    public void ToMemberId_NegatesAlumniId()
    {
        AlumniMemberProjector.ToMemberId(42).Should().Be(-42);
        AlumniMemberProjector.ToMemberId(1).Should().Be(-1);
    }

    [TestMethod]
    public void FromMemberId_RoundTripsNegativeIds()
    {
        AlumniMemberProjector.FromMemberId(-42).Should().Be(42);
    }

    [TestMethod]
    public void FromMemberId_ReturnsNullForRealMemberIds()
    {
        AlumniMemberProjector.FromMemberId(0).Should().BeNull();
        AlumniMemberProjector.FromMemberId(42).Should().BeNull();
    }

    [TestMethod]
    public void Project_NullMemberType_ReturnsNull()
    {
        new AlumniMemberProjector()
            .Project(new Ph.Alumni.Data.AlumniRecord { Email = "x@y.z" }, memberType: null)
            .Should().BeNull();
    }

    [TestMethod]
    public void Project_NullAlumniRecord_Throws()
    {
        FluentActions.Invoking(
            () => new AlumniMemberProjector().Project(null!, memberType: null))
            .Should().Throw<ArgumentNullException>();
    }
}
