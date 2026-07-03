using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.MockAts;
using Ph.Import.Ats.FakeAts;
using Ph.SignalR.Hubs;

namespace Ph.Import.Tests.MockAts;

/// <summary>
/// Verifies the <see cref="FakeAtsConfig.OmitLocationPoints"/> flag, which lets the mock ATS produce
/// point-less locations so the geocoding integration can be exercised end-to-end.
/// </summary>
[TestClass]
public class FakeVacancyServiceGeocodingTests
{
    private static FakeVacancyService CreateService(bool omitPoints)
    {
        var config = new FakeAtsConfig
        {
            NumberOfVacancies = 5,
            Delay = false,
            CompanyName = "TestCo",
            OmitLocationPoints = omitPoints,
        };

        return new FakeVacancyService(new Mock<IImportHubClientService>().Object, Options.Create(config));
    }

    [TestMethod]
    public async Task GetAllNewContent_ByDefault_LocationsHavePoints()
    {
        var service = CreateService(omitPoints: false);

        var result = await service.GetAllNewContentAsync(CancellationToken.None);

        var locations = result.Data!.SelectMany(v => v.Locations).ToList();
        locations.Should().NotBeEmpty();
        // The mock normally supplies coordinates for its known cities, so at least some points are present.
        locations.Should().Contain(l => l.Point != null, because: "the mock supplies coordinates by default");
    }

    [TestMethod]
    public async Task GetAllNewContent_WhenOmitLocationPoints_StripsRandomPointsButKeepsDemoPoints()
    {
        var service = CreateService(omitPoints: true);

        var result = await service.GetAllNewContentAsync(CancellationToken.None);

        var locations = result.Data!.SelectMany(v => v.Locations).ToList();
        locations.Should().NotBeEmpty(because: "vacancies still have locations - just (mostly) no coordinates");

        // Random vacancies are stripped so geocoding has work to do...
        locations.Should().Contain(l => l.Point == null, because: "random vacancy points are stripped");

        // ...but the hand-curated demos always retain their hardcoded coordinates (same protection as drift).
        locations.Should().Contain(l => l.Point != null, because: "demo vacancies keep their hardcoded points");

        // City/Region/Country must survive so an address can still be built for geocoding.
        locations.Should().AllSatisfy(l => l.City.Should().NotBeNullOrWhiteSpace());
    }

    [TestMethod]
    public async Task GetJobJson_WhenOmitLocationPoints_StripsPoints()
    {
        // The single-vacancy path (fetch by id) must honour the flag too, not just the batch path.
        var service = CreateService(omitPoints: true);

        var json = await service.GetJobJsonAsync("some-id", CancellationToken.None);

        var vacancy = System.Text.Json.JsonSerializer.Deserialize<Ph.Ats.MockAts.Models.FakeVacancy>(json);
        vacancy!.Locations.Should().OnlyContain(l => l.Point == null,
            because: "a vacancy fetched by id should also have its points stripped");
    }
}
