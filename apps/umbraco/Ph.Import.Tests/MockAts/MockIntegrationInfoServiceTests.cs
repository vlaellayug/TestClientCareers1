using FluentAssertions;
using Microsoft.Extensions.Options;
using Ph.Ats.MockAts;
using Ph.Ats.MockAts.Drift;
using Ph.BasePackage.Models;

namespace Ph.Import.Tests.MockAts;

/// <summary>
/// Verifies that <see cref="MockIntegrationInfoService"/> surfaces the current <see cref="FakeAtsConfig"/>
/// through the integration-checks UI.
/// </summary>
[TestClass]
public class MockIntegrationInfoServiceTests
{
    private static async Task<List<IntegrationCheck>> RunChecks(FakeAtsConfig config) =>
        await new MockIntegrationInfoService(Options.Create(config)).GetIntegrationChecksAsync();

    private static IntegrationCheck Check(List<IntegrationCheck> checks, string name) =>
        checks.Single(c => c.Name == name);

    [TestMethod]
    public async Task Checks_SurfaceVacancyCountAndCompanyName()
    {
        var checks = await RunChecks(new FakeAtsConfig { NumberOfVacancies = 42, CompanyName = "Acme" });

        Check(checks, "Vacancies generated").Message.Should().Contain("42");
        Check(checks, "Company name").Message.Should().Contain("Acme");
    }

    [TestMethod]
    public async Task Checks_DefaultConfig_HasNoWarningsOrErrors()
    {
        var checks = await RunChecks(new FakeAtsConfig());

        checks.Should().NotBeEmpty();
        checks.Should().NotContain(c => c.Status == IntegrationStatus.Error);
        checks.Should().NotContain(c => c.Status == IntegrationStatus.Warning);
    }

    [TestMethod]
    public async Task Checks_DelayFlag_ReflectsState()
    {
        var on = Check(await RunChecks(new FakeAtsConfig { Delay = true, DelaySeconds = 7 }), "Artificial delay");
        on.Status.Should().Be(IntegrationStatus.Info);
        on.Message.Should().Contain("7");

        var off = Check(await RunChecks(new FakeAtsConfig { Delay = false }), "Artificial delay");
        off.Status.Should().Be(IntegrationStatus.Success);
    }

    [TestMethod]
    public async Task Checks_OmitLocationPoints_ReflectsState()
    {
        var on = Check(await RunChecks(new FakeAtsConfig { OmitLocationPoints = true }), "Location coordinates");
        on.Status.Should().Be(IntegrationStatus.Info);
        on.Message.Should().Contain("omitted");

        var off = Check(await RunChecks(new FakeAtsConfig { OmitLocationPoints = false }), "Location coordinates");
        off.Status.Should().Be(IntegrationStatus.Success);
    }

    [TestMethod]
    public async Task Checks_ActiveDrift_IsSurfacedAsInfo()
    {
        var config = new FakeAtsConfig
        {
            Drift = new MockAtsDriftConfig { Tick = 3, UpdatePercentage = 20, AddCount = 2, RemoveCount = 1, Seed = 555 }
        };

        var drift = Check(await RunChecks(config), "Drift simulation");
        drift.Status.Should().Be(IntegrationStatus.Info);
        drift.Message.Should().Contain("tick 3").And.Contain("20%").And.Contain("555");
    }

    [TestMethod]
    public async Task Checks_SummaryFailure_IsSurfacedAsWarning()
    {
        var config = new FakeAtsConfig { Drift = new MockAtsDriftConfig { SimulateSummaryFailure = true } };

        Check(await RunChecks(config), "Simulated summary failure").Status.Should().Be(IntegrationStatus.Warning);
    }
}
