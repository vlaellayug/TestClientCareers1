using Microsoft.Extensions.Options;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;

namespace Ph.Ats.MockAts
{
    /// <summary>
    /// Always-passing implementation of <see cref="IIntegrationInfoService"/> for the Mock ATS.
    /// Used so the back-office integration-checks UI has something to render when running on FakeAts.
    /// </summary>
    /// <remarks>
    /// The Mock ATS has no remote endpoint, so the "checks" instead surface the current <see cref="FakeAtsConfig"/>
    /// so an operator can see at a glance how the mock is configured (vacancy count, delay, drift, geocoding, etc.).
    /// </remarks>
    public sealed class MockIntegrationInfoService : IIntegrationInfoService
    {
        private readonly FakeAtsConfig config;

        public MockIntegrationInfoService(IOptions<FakeAtsConfig> config)
        {
            this.config = config.Value;
        }

        public bool SupportsIntegrationJson => false;

        public bool SupportsIntegrationChecks => true;

        public Task<string> GetIntegrationJsonAsync() => Task.FromResult(string.Empty);

        public Task<string> GetCustomFieldsJsonAsync() => Task.FromResult(string.Empty);

        public Task<List<IntegrationCheck>> GetIntegrationChecksAsync()
        {
            var checks = new List<IntegrationCheck>
            {
                ReachableCheck(),
                VacancyCountCheck(),
                CompanyNameCheck(),
                DelayCheck(),
                LocationPointsCheck(),
                DriftCheck(),
                SummaryFailureCheck(),
            };

            return Task.FromResult(checks);
        }

        private static IntegrationCheck ReachableCheck() => new()
        {
            Name = "Mock ATS reachable",
            Status = IntegrationStatus.Success,
            Description = "The Mock ATS has no remote endpoint to test, so this always passes.",
            Message = "OK"
        };

        private IntegrationCheck VacancyCountCheck() => new()
        {
            Name = "Vacancies generated",
            Status = IntegrationStatus.Success,
            Description = "Number of random vacancies generated per import (in addition to the fixed demo vacancies).",
            Message = $"{config.NumberOfVacancies} random vacancies per import (plus the curated demos)."
        };

        private IntegrationCheck CompanyNameCheck() => new()
        {
            Name = "Company name",
            Status = IntegrationStatus.Success,
            Description = "Company name substituted into generated job descriptions.",
            Message = $"\"{config.CompanyName}\""
        };

        private IntegrationCheck DelayCheck()
        {
            var check = new IntegrationCheck
            {
                Name = "Artificial delay",
                Description = "When enabled, the mock pauses between generating and returning vacancies to simulate a slow ATS."
            };

            if (config.Delay)
            {
                check.Status = IntegrationStatus.Info;
                check.Message = $"Enabled — {config.DelaySeconds}s delay per fetch.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = "Disabled (no delay).";
            }

            return check;
        }

        private IntegrationCheck LocationPointsCheck()
        {
            var check = new IntegrationCheck
            {
                Name = "Location coordinates",
                Description = "Whether generated vacancies include lat/lng. When omitted, the geocoding integration can fill them in."
            };

            if (config.OmitLocationPoints)
            {
                check.Status = IntegrationStatus.Info;
                check.Message = "Points omitted on random vacancies — geocoding (if enabled) will resolve them. Demo vacancies keep their hardcoded points.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = "Every location is given a coordinate (geocoding not exercised).";
            }

            return check;
        }

        private IntegrationCheck DriftCheck()
        {
            var check = new IntegrationCheck
            {
                Name = "Drift simulation",
                Description = "Simulates a real ATS's content changing between imports, for exercising the summary-skip fast-path."
            };

            if (config.Drift.IsActive)
            {
                check.Status = IntegrationStatus.Info;
                check.Message = $"Active at tick {config.Drift.Tick} (seed {config.Drift.Seed}): "
                    + $"{config.Drift.UpdatePercentage}% updated, {config.Drift.AddCount} added, {config.Drift.RemoveCount} removed per tick.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = "Off — the mock reports identical content on every fetch.";
            }

            return check;
        }

        private IntegrationCheck SummaryFailureCheck()
        {
            var check = new IntegrationCheck
            {
                Name = "Simulated summary failure",
                Description = "When enabled, the summary fetch returns a Danger alert so the import's abort-on-failure guard can be tested."
            };

            if (config.Drift.SimulateSummaryFailure)
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = "Enabled — imports will abort during the summary fetch. Turn off for normal operation.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = "Disabled (summaries fetch normally).";
            }

            return check;
        }
    }
}
