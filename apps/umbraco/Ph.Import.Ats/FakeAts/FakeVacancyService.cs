using System.Text.Json;
using Microsoft.Extensions.Options;
using Ph.Ats.MockAts;
using Ph.Ats.MockAts.Drift;
using Ph.Ats.MockAts.Models;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;

namespace Ph.Import.Ats.FakeAts
{
    /// <summary>
    /// Fake / mock ATS source for the import pipeline. Generates vacancies deterministically from configurable
    /// seeds and (optionally) applies a tick-based drift overlay so the summary-skip fast-path can be exercised
    /// without a live ATS.
    /// </summary>
    /// <remarks>
    /// Implements both <see cref="IExternalDataService{FakeVacancy}"/> (the existing full-fetch path) and
    /// <see cref="IExternalDataWithSignals{FakeVacancy}"/> (the new summary-skip pass). The pipeline prefers the
    /// signals path when available, falling back to the full fetch when bypass is forced (Force mode, empty index,
    /// scheduled refresh window). See <c>Ph.Import.Core/AGENTS.md</c> for the broader summary-skip story.
    /// </remarks>
    public sealed class FakeVacancyService : IExternalDataService<FakeVacancy>, IExternalDataWithSignals<FakeVacancy>, IJobJsonService, IAtsConfigService
    {
        private readonly IImportHubClientService hubClientService;
        private readonly FakeAtsConfig config;

        /// <summary>
        /// Seed for the random-content generator. Held as a constant so re-runs produce the same baseline set
        /// of vacancies — drift is layered on top of this, never replacing it.
        /// </summary>
        private const int VacancyContentSeed = 123456789;

        public FakeVacancyService(IImportHubClientService hubClientService, IOptions<FakeAtsConfig> options)
        {
            this.hubClientService = hubClientService;
            this.config = options.Value;
        }

        public bool SupportsJobJson => true;

        public string EndpointUrl => "https://www.example.com/fake-ats-endoint/api/";

        public string Username => "faker";

        public bool SupportsJobSearch => false;

        public Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var vacancy = RandomVacancyGenerator.GetRandomVacancy(new Random(GetDeterministicSeed(id)), companyName: config.CompanyName);
            vacancy.Id = id;
            StripLocationPointsIfConfigured(vacancy);

            return Task.FromResult(JsonSerializer.Serialize(vacancy) ?? string.Empty);
        }

        public string GetConfigJson()
        {
            var configJson = new
            {
                VacanciesToCreate = config.NumberOfVacancies,
                Password = "a1b'@cdefghijklmonp!",
                SomeOtherValue = "This is test data",
                Drift = new
                {
                    config.Drift.Tick,
                    config.Drift.UpdatePercentage,
                    config.Drift.AddCount,
                    config.Drift.RemoveCount,
                    config.Drift.Seed,
                    config.Drift.SimulateSummaryFailure,
                    Active = config.Drift.IsActive,
                },
            };

            return JsonSerializer.Serialize(configJson);
        }

        public async Task<DataResponse<FakeVacancy>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await hubClientService.SendInfoAlertAsync($"Hold on, as we are about to generate {config.NumberOfVacancies} random fake vacancies...", cancellationToken);

            var baseline = BuildBaselineVacancies();
            var drift = MockAtsDriftCalculator.Calculate(baseline.Select(v => v.Id).ToArray(), config.Drift);

            var vacancies = ApplyDrift(baseline, drift);

            await DelayIfConfigured(cancellationToken);

            return new DataResponse<FakeVacancy> { Data = vacancies };
        }

        /// <inheritdoc />
        public async Task<DataResponse<JobChangeSignal>> GetSummariesAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Operator-triggered "the ATS went bang" simulation — exercises the summary-fetch-failure guard.
            if (config.Drift.SimulateSummaryFailure)
            {
                await hubClientService.SendWarningAlertAsync("MockAts drift: SimulateSummaryFailure is on — returning a Danger alert with no data.", cancellationToken);
                return new DataResponse<JobChangeSignal>
                {
                    Alerts = { new AlertModel(AlertType.Danger, "Mock ATS simulated summary failure (Drift.SimulateSummaryFailure = true).") },
                };
            }

            await hubClientService.SendInfoAlertAsync($"Fetching mock ATS summaries (drift tick = {config.Drift.Tick}, active = {config.Drift.IsActive})...", cancellationToken);

            var baseline = BuildBaselineVacancies();
            var drift = MockAtsDriftCalculator.Calculate(baseline.Select(v => v.Id).ToArray(), config.Drift);

            var signals = new List<JobChangeSignal>(baseline.Count + drift.Additions.Count);

            foreach (var vacancy in baseline)
            {
                if (drift.Removals.Contains(vacancy.Id))
                {
                    continue; // simulated "removed from ATS"
                }

                var sourceUpdatedAt = ResolveSourceUpdatedAt(vacancy, drift);
                signals.Add(new JobChangeSignal(vacancy.Id, sourceUpdatedAt));
            }

            foreach (var addedId in drift.Additions)
            {
                var syntheticBaseline = MockAtsDriftCalculator.GetSyntheticCreateDate(addedId, config.Drift.Seed);
                drift.Updates.TryGetValue(addedId, out var bumped); // additions never appear in Updates today but defensive
                var ts = bumped == default ? syntheticBaseline : bumped;
                signals.Add(new JobChangeSignal(addedId, new DateTimeOffset(DateTime.SpecifyKind(ts, DateTimeKind.Utc), TimeSpan.Zero)));
            }

            return new DataResponse<JobChangeSignal> { Data = signals };
        }

        /// <inheritdoc />
        public async Task<DataResponse<FakeVacancy>> GetDetailsAsync(IReadOnlyCollection<string> identifiers, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (identifiers is null || identifiers.Count == 0)
            {
                return new DataResponse<FakeVacancy> { Data = [] };
            }

            var requested = new HashSet<string>(identifiers.Where(id => !string.IsNullOrWhiteSpace(id)), StringComparer.OrdinalIgnoreCase);

            var baseline = BuildBaselineVacancies();
            var baselineById = baseline.ToDictionary(v => v.Id, StringComparer.OrdinalIgnoreCase);
            var drift = MockAtsDriftCalculator.Calculate(baseline.Select(v => v.Id).ToArray(), config.Drift);

            var details = new List<FakeVacancy>(requested.Count);

            foreach (var id in requested)
            {
                if (drift.Removals.Contains(id))
                {
                    continue; // requested but removed — caller will see fewer than asked, which is fine
                }

                if (baselineById.TryGetValue(id, out var existing))
                {
                    var clone = CloneWithDriftedTimestamp(existing, drift);
                    details.Add(clone);
                    continue;
                }

                if (drift.Additions.Contains(id, StringComparer.OrdinalIgnoreCase))
                {
                    details.Add(BuildSyntheticVacancy(id, drift));
                    continue;
                }

                // Unknown id (e.g. an Azure-side leftover) — skip; matches what real ATS adapters do.
            }

            await DelayIfConfigured(cancellationToken);

            return new DataResponse<FakeVacancy> { Data = details };
        }

        // ----- Helpers --------------------------------------------------------------------------------

        /// <summary>
        /// Builds the unmutated baseline list — demos first, then random. Deterministic given <see cref="VacancyContentSeed"/>
        /// and <see cref="FakeAtsConfig.NumberOfVacancies"/>.
        /// </summary>
        /// <remarks>
        /// Switched from the original <c>static Random seed = new(123456789)</c> shared field (which caused per-request
        /// non-determinism — the RNG state advanced on every call) to a fresh seeded instance per build. Trade-off:
        /// slightly more allocation; gain: bit-for-bit reproducible imports.
        /// </remarks>
        private List<FakeVacancy> BuildBaselineVacancies()
        {
            var rng = new Random(VacancyContentSeed);

            var demos = DemoVacancyGenerator.GetVacanciesForDemo(rng);
            var randoms = RandomVacancyGenerator.GetRandomVacancies(config.NumberOfVacancies, rng, config.CompanyName).ToList();

            // Only the random vacancies have their points stripped - the hand-curated demos always keep their
            // hardcoded coordinates (same protection they get from drift), so demos stay stable.
            foreach (var vacancy in randoms)
            {
                StripLocationPointsIfConfigured(vacancy);
            }

            var all = new List<FakeVacancy>(demos.Count + randoms.Count);
            all.AddRange(demos);
            all.AddRange(randoms);

            return all;
        }

        /// <summary>
        /// When <see cref="FakeAtsConfig.OmitLocationPoints"/> is set, removes the coordinates from a vacancy's
        /// locations so only City/Region/Country remain. This is what lets the geocoding integration be exercised
        /// against the mock ATS - geocoding only fills in locations that are missing a point.
        /// </summary>
        /// <remarks>
        /// Hand-curated demo vacancies are never passed here - they always retain their hardcoded points.
        /// </remarks>
        private void StripLocationPointsIfConfigured(FakeVacancy vacancy)
        {
            if (!config.OmitLocationPoints)
            {
                return;
            }

            foreach (var location in vacancy.Locations)
            {
                location.Point = null;
            }
        }

        /// <summary>
        /// Returns a new list containing the baseline minus removals, with updated timestamps and the synthetic adds.
        /// </summary>
        private List<FakeVacancy> ApplyDrift(IReadOnlyList<FakeVacancy> baseline, MockAtsDriftResult drift)
        {
            var output = new List<FakeVacancy>(baseline.Count + drift.Additions.Count);

            foreach (var vacancy in baseline)
            {
                if (drift.Removals.Contains(vacancy.Id))
                {
                    continue;
                }

                output.Add(CloneWithDriftedTimestamp(vacancy, drift));
            }

            foreach (var addedId in drift.Additions)
            {
                output.Add(BuildSyntheticVacancy(addedId, drift));
            }

            return output;
        }

        /// <summary>
        /// Produces a shallow clone of the vacancy with the drift overlay&apos;s <see cref="MockAtsDriftResult.Updates"/>
        /// applied to <see cref="FakeVacancy.UpdateDate"/>. We clone rather than mutate so re-running the calculator
        /// in the same scope (summaries + details) doesn&apos;t double-apply.
        /// </summary>
        private static FakeVacancy CloneWithDriftedTimestamp(FakeVacancy source, MockAtsDriftResult drift)
        {
            if (!drift.Updates.TryGetValue(source.Id, out var bumped))
            {
                return source;
            }

            return new FakeVacancy
            {
                Id = source.Id,
                Title = source.Title,
                Title_Es = source.Title_Es,
                Type = source.Type,
                Teams = source.Teams,
                Description = source.Description,
                Description_Es = source.Description_Es,
                AdditionalDescription = source.AdditionalDescription,
                Locations = source.Locations,
                CreateDate = source.CreateDate,
                UpdateDate = bumped,
                DueDate = source.DueDate,
                WorkPattern = source.WorkPattern,
                Division = source.Division,
                ApplicationUrl = source.ApplicationUrl,
                Salary = source.Salary,
                AdditionalText = source.AdditionalText,
                QuestionsRaw = source.QuestionsRaw,
                IsDeleted = source.IsDeleted,
            };
        }

        /// <summary>
        /// Generates a vacancy for a synthetic drift-added id. Reuses <see cref="RandomVacancyGenerator"/> with a
        /// seed derived from the id, then stamps the synthetic create/update dates so the result is deterministic.
        /// </summary>
        private FakeVacancy BuildSyntheticVacancy(string id, MockAtsDriftResult drift)
        {
            var vacancy = RandomVacancyGenerator.GetRandomVacancy(new Random(GetDeterministicSeed(id)), companyName: config.CompanyName);
            vacancy.Id = id;
            vacancy.CreateDate = MockAtsDriftCalculator.GetSyntheticCreateDate(id, config.Drift.Seed);
            vacancy.UpdateDate = drift.Updates.TryGetValue(id, out var bumped) ? bumped : vacancy.CreateDate;
            StripLocationPointsIfConfigured(vacancy);
            return vacancy;
        }

        /// <summary>
        /// Resolves the <c>SourceUpdatedAt</c> that should appear on the summary entry for an existing vacancy,
        /// taking the drift overlay into account when present.
        /// </summary>
        private static DateTimeOffset? ResolveSourceUpdatedAt(FakeVacancy vacancy, MockAtsDriftResult drift)
        {
            if (drift.Updates.TryGetValue(vacancy.Id, out var bumped))
            {
                return new DateTimeOffset(DateTime.SpecifyKind(bumped, DateTimeKind.Utc), TimeSpan.Zero);
            }

            // Use the same convention the explicit ISourceChangeSignal implementation does — UpdateDate first,
            // CreateDate as fallback. Keeps summaries and details aligned by construction.
            if (vacancy.UpdateDate is { } updated && updated != default)
            {
                return new DateTimeOffset(DateTime.SpecifyKind(updated, DateTimeKind.Utc), TimeSpan.Zero);
            }
            if (vacancy.CreateDate != default)
            {
                return new DateTimeOffset(DateTime.SpecifyKind(vacancy.CreateDate, DateTimeKind.Utc), TimeSpan.Zero);
            }
            return null;
        }

        private async Task DelayIfConfigured(CancellationToken cancellationToken)
        {
            if (!config.Delay)
            {
                return;
            }

            var delayPeriod = TimeSpan.FromSeconds(config.DelaySeconds);
            await hubClientService.SendWarningAlertAsync($"Introducing an artificial delay of {delayPeriod} to make things more realistic...!", cancellationToken);
            await Task.Delay(delayPeriod, cancellationToken);
        }

        /// <summary>
        /// Stable djb2-style hash of the id string, used to seed Random so the same id always produces the same vacancy.
        /// </summary>
        private static int GetDeterministicSeed(string id)
        {
            unchecked
            {
                int hash = 5381;
                foreach (char c in id)
                {
                    hash = hash * 33 ^ c;
                }
                return hash;
            }
        }

        public Task<string> SearchJobsAsync(string? id = null, string? reference = null, string? keyword = null)
        {
            throw new NotImplementedException();
        }

        Task<DataResponse<AtsJob>> IJobJsonService.SearchJobsAsync(string? id, string? reference, string? keyword, CancellationToken ct)
        {
            throw new NotImplementedException();
        }
    }
}
