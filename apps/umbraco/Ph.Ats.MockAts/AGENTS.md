# AGENTS.md

## What This Project Does

Mock ATS used for local development and testing. Two roles:

1. Generates random and fixed demo vacancies for the import pipeline (consumed by `Ph.Import.Ats/FakeAts/`).
2. Provides an EasyApply provider adapter, form builder, lookup catalogue, submission mapper, and integration-info service so the generic application API can be exercised without a real ATS.

DI for the import side lives in `Ph.Import.Ats/FakeAts/FakeImportComposer.cs`. DI for the EasyApply side lives in `Ph.EasyApply/Composer.cs` (`FakeAtsApplyComposer`).

## Summary-Skip Drift Simulator

`FakeVacancyService` implements `IExternalDataWithSignals<FakeVacancy>` so the shared summary-skip pipeline can be exercised end-to-end without a live ATS sandbox. By default the simulator is **off** — every fetch returns identical content, exactly like before, so demos and casual dev work are unaffected.

Drift is a pure function of `(Tick, Seed, candidate ids, knobs)` — see `MockAtsDriftCalculator`. No state persists between runs. Bumping the Tick produces a deterministic, reproducible set of mutations.

Configure via `FakeAts:Drift` in `appsettings.Local.json`:

```jsonc
"FakeAts": {
  "NumberOfVacancies": 300,
  "Drift": {
    "Tick": 0,                    // 0 = no drift (default). Bump to advance.
    "UpdatePercentage": 0,        // 0–100, % of non-demo jobs whose UpdateDate bumps each tick
    "AddCount": 0,                // synthetic new ids injected each tick
    "RemoveCount": 0,             // non-demo ids hidden from the summary each tick
    "Seed": 987654321,            // separate from the vacancy-content seed
    "SimulateSummaryFailure": false  // returns a Danger alert → exercises the abort-on-failure guard
  }
}
```

Or at runtime via the dev-only controller (auth: same `Import:RunKey` the regular import endpoint uses):

```
GET  /Umbraco/Surface/MockAtsDrift/State?key={RunKey}
POST /Umbraco/Surface/MockAtsDrift/Set?key={RunKey}&tick=1&updatePercentage=20&addCount=2&removeCount=1
POST /Umbraco/Surface/MockAtsDrift/Reset?key={RunKey}
```

The controller returns 404 unless `Import:AtsProvider = "FakeAts"`. Overrides are per-process — restart the app to revert to the on-disk config.

### Mental model — Tick is a snapshot, not a delta

This is the most important thing to internalise about the simulator:

> **Each `Tick` describes a complete snapshot of the simulated ATS at that point in time. The import pipeline reconciles the index against whatever the snapshot says the ATS looks like now. Tick is *not* a delta applied on top of the previous tick.**

The drift calculator is a pure function of `(Tick, Seed, knobs)`. There's no persisted state between runs, so the same Tick always describes the same ATS. Consequences worth knowing about:

- **Re-running the same Tick is a no-op.** If `Tick = 2, AddCount = 2`, the first import creates the 2 synthetic ids. The second import sees the *same* snapshot — 2 ids with matching `SourceUpdatedAt` already in the index — and does zero CRUD work. `AddCount` does not mean "add 2 per run." It means "at this tick, the ATS has these 2 extra jobs."

- **Advancing the Tick is a re-snapshot, not a delta.** Going from `Tick = 2` to `Tick = 3` with `AddCount = 2`:
  - Tick 3 produces 2 *new* synthetic ids (`mock-drift-{Seed}-3-0/1`), distinct from tick 2's.
  - The 2 tick-2 synthetics are **not** in tick 3's snapshot → the diff loop sees them as deleted from source and queues them for delete.
  - `RemoveCount` selection also re-rolls because the tick is in the hash → a different random job is hidden, and the previously-hidden one re-appears as a create.

- **For "see something change every run", drift the `UpdateDate` rather than churning the add/remove sets.** `Tick = 1, UpdatePercentage = 30, AddCount = 0, RemoveCount = 0` then bump the Tick → each tick re-picks a fresh ~30% of non-demo jobs to bump → predictable update CRUDs, no orphan creates/deletes.

- **`Seed` is independent.** Bumping the Seed at the same Tick produces a different mutation pattern. Useful when you want a different set of jobs picked without advancing time.

If your test scenario needs additions to persist across ticks ("tick 2 adds 2 jobs, tick 3 adds 2 more, total 4"), the simulator doesn't support that today — additions are per-tick. A `CarryAdditionsForwardTicks` knob would be a sensible follow-up if this turns out to bite in practice.

### Protected demos

Hand-curated demo vacancies (the 13 hardcoded ids in `DemoVacancyGenerator`) are excluded from both the update and remove pools. Their timestamps never drift, they're never hidden, so demos remain stable across ticks. Synthetic additions are layered on top.

### Test scenarios it enables

All "Expected" outcomes describe the *first* import after the config change. Re-running the same Tick produces zero CRUD — see the Mental Model section above.

| Scenario | Setup | Expected (first run after change) |
|---|---|---|
| Steady state | `Tick = 0` | 0 detail fetches, 0 CRUD, 0 webhooks |
| Updates | `Tick = 1, UpdatePercentage = 10` | ~10% of non-demo jobs flagged as changed → update CRUDs |
| New jobs | `Tick = 1, AddCount = 1` | 1 synthetic id appears in the snapshot → 1 create CRUD |
| Removed jobs | `Tick = 1, RemoveCount = 1` | 1 non-demo id hidden from the snapshot → 1 delete CRUD |
| Mass-delete cap | `RemoveCount > 25%` of index | Import aborts with `EnforceDeleteCapAsync` Danger |
| Summary failure | `SimulateSummaryFailure = true` | Import aborts pre-diff (no deletes proposed) |
| Periodic refresh | Wait past `FullRefreshInterval` | Bypasses summary-skip; full detail fan-out |
| Force mode | Dashboard "Force" | Rewrites every job even with `Tick = 0` |
| Continuous churn | `Tick = N, UpdatePercentage = 20`; bump N each run | Each tick picks a fresh ~20% to bump → predictable updates, no orphans |

### Reproducibility note

The original `FakeVacancyService` used a `static Random seed = new(123456789)` shared across requests — the RNG state advanced on every call, so two consecutive imports could return slightly different vacancy sets. Drift work fixed this: the service now constructs a fresh `Random(VacancyContentSeed)` per build, so the baseline is bit-for-bit reproducible and drift is the only source of change between imports.

## Geocoding Simulation

The mock supplies a lat/lng for every generated location, so the geocoding integration (`GeocodeMissingPointsAsync`, which only fills in *missing* points — see `Ph.Import.Ats/AGENTS.md`) never fires by default.

Set `FakeAts:OmitLocationPoints = true` to strip coordinates from the **random** vacancies (City/Region/Country survive) so geocoding has work to do. Combine with geocoding enabled (`Google:Enabled = true` + `Google:GeocodingApiKey`, see `Ph.Geocoding`) to exercise the path end-to-end.

The strip happens at a single chokepoint in `FakeVacancyService.BuildBaselineVacancies` (plus the fetch-by-id and synthetic-drift paths). Like drift, it **excludes the hand-curated demos** — they always keep their hardcoded points, so demos stay stable.

## EasyApply Simulation

- Screening questions are stored as v2-shaped JSON in `FakeVacancy.QuestionsRaw` and indexed verbatim into `AzureJob.QuestionsRaw`.
- Demo vacancies are deterministic — same demo key always yields the same payload.
- Random vacancies use the existing seeded `Random` for repeatability.
- `GetStatusAsync` uses a stable FNV-1a hash to mark ~10% of `(candidateId, jobId)` pairs as already-applied.
- Submissions are not persisted — `SubmitAsync` returns a deterministic `applicationId` derived from the request.

See [README.md](README.md) for component summary and configuration.
