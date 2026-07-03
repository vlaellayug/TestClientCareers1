using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.Alumni.Api;

namespace Ph.Alumni.Tests.Api;

/// <summary>
/// Covers the <see cref="AcceptLanguage"/> parser used by the alumni
/// controllers to pick a culture off the incoming Accept-Language header.
/// </summary>
[TestClass]
public class AcceptLanguageTests
{
    private static HttpRequest RequestWithHeader(string? value)
    {
        var ctx = new DefaultHttpContext();
        if (value is not null)
        {
            ctx.Request.Headers.AcceptLanguage = value;
        }
        return ctx.Request;
    }

    [TestMethod]
    public void FirstOrDefault_NoHeader_ReturnsNull()
    {
        AcceptLanguage.FirstOrDefault(RequestWithHeader(null)).Should().BeNull();
    }

    [TestMethod]
    public void FirstOrDefault_EmptyHeader_ReturnsNull()
    {
        AcceptLanguage.FirstOrDefault(RequestWithHeader(string.Empty)).Should().BeNull();
    }

    [TestMethod]
    public void FirstOrDefault_SingleCulture_ReturnedAsIs()
    {
        AcceptLanguage.FirstOrDefault(RequestWithHeader("pt")).Should().Be("pt");
    }

    [TestMethod]
    public void FirstOrDefault_RegionalCulture_ReturnedAsIs()
    {
        AcceptLanguage.FirstOrDefault(RequestWithHeader("en-US")).Should().Be("en-US");
    }

    [TestMethod]
    public void FirstOrDefault_WeightedList_TakesFirstEntry()
    {
        AcceptLanguage.FirstOrDefault(RequestWithHeader("pt-BR,pt;q=0.9,en-US;q=0.8")).Should().Be("pt-BR");
    }

    [TestMethod]
    public void FirstOrDefault_QValueOnFirstEntry_Stripped()
    {
        AcceptLanguage.FirstOrDefault(RequestWithHeader("es;q=0.9")).Should().Be("es");
    }

    [TestMethod]
    public void FirstOrDefault_TrimsWhitespace()
    {
        AcceptLanguage.FirstOrDefault(RequestWithHeader("  pt  ,en-US")).Should().Be("pt");
    }

    [TestMethod]
    public void FirstOrDefault_OnlyCommas_ReturnsNull()
    {
        AcceptLanguage.FirstOrDefault(RequestWithHeader(",,,")).Should().BeNull();
    }
}
