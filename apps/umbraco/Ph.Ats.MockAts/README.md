# Mock "Fake Vacancy" ATS

This project simulates a complete ATS for local development and testing. It generates random and demo vacancies for the import pipeline, and exposes EasyApply adapter, form builder, lookup data, and a submission mapper so the generic application API can be exercised end-to-end without hitting a real ATS.

The import-side wiring lives in `Ph.Import.Ats/FakeAts/`. The EasyApply-side wiring is registered in `Ph.EasyApply/Composer.cs` (`FakeAtsApplyComposer`).

## Vacancy Generation

- `RandomVacancyGenerator.GetRandomVacancy(Random rnd)` — pseudo-random vacancy with realistic dependent values (job title, team, locations).
- `RandomVacancyGenerator.GetRandomVacancies(int num, Random seed)` — yields multiple random vacancies; determinism comes from the supplied `Random`.
- `DemoVacancyGenerator.GetVacanciesForDemo(Random rnd)` — fixed list of demo vacancies with stable IDs, used by Beamery / overlay demos.

## EasyApply Simulation

When `Features:ApplicationFormProvider = "Mock"` and `Import:AtsProvider = "FakeAts"`, the generic EasyApply API serves the Mock adapter for `/jobsapi/v1/application/...` calls.

| Component | Purpose |
|---|---|
| `Models/MockScreeningQuestion.cs` | Schema for the v2-shaped screening question set serialised into `QuestionsRaw`. |
| `MockScreeningQuestionGenerator.cs` | Generates demo (deterministic) and random (seeded) `MockScreeningQuestionSet` JSON. |
| `MockLookupCatalogue.cs` | Static lookup data for `countries`, `regions`, `schools`. |
| `MockIntegrationInfoService.cs` | Always-passing `IIntegrationInfoService` implementation for the back-office checks UI. |
| `EasyApply/MockApplicationProviderAdapter.cs` | Generic adapter — form, lookups, status, submit, raw payload. |
| `EasyApply/MockApplicationFormBuilder.cs` | Translates `QuestionsRaw` into the v2 generic form contract. |
| `EasyApply/MockApplicationSubmissionMapper.cs` | Diagnostic JSON dump used by `GenerateRawPayloadAsync`. |
| `Sources/MockAzureApplicationFormSource.cs` (in `Ph.EasyApply`) | Resolves form seed data from Azure Search. |

### Determinism

- Demo vacancies use stable IDs and stable demo keys — the same job ID always yields the same form and same screening questions.
- Random vacancies use the seeded `Random` already threaded through the import pipeline; same seed yields the same vacancies and screening sets.
- `GetStatusAsync` — `hasApplied` is `true` for ~10% of `(candidateId, jobId)` pairs via FNV-1a 32-bit hash (deterministic, repeatable).
- `SubmitAsync` — `applicationId` and `completionHash` are derived from `jobId + submissionId/candidateId`, so re-submitting the same payload yields the same IDs.

### Screening Question Permutations

Demo vacancies keep a dedicated empty case and otherwise use comprehensive screening sets. Each non-empty deterministic set includes text, textarea, single-select, multi-select, checkbox, required and optional fields, option metadata, and local validation. Some sets also exercise required cover-letter upload, defaults, helper copy, HTML descriptions, conditional visibility, and API-backed validation through `validateMockAnswer`.

| Key | Coverage |
|---|---|
| `none` | No screening questions |
| `engineering` | Full engineering-oriented set, including required cover letter, API validation, helper copy, and conditional visibility |
| `customer-support` | Full support-oriented set, including default values and conditional weekend consent |
| `healthcare` | Full healthcare-oriented set, including required cover letter, API validation, and compliance consent |
| `retail` | Full retail-oriented set with travel, seasonal, and skills questions |
| `leadership` | Full leadership-oriented set with required cover letter and HTML guidance copy |
| `text-only`, `selects`, `consent`, `all-types` | Backwards-compatible keys; now also include all screening control types |

About 25% of random vacancies have no screening questions to simulate the empty case.

## Configuration

| Setting | Default | Purpose |
|---|---|---|
| `FakeAts:NumberOfVacancies` | 300 | Number of random vacancies to generate per import run |
| `FakeAts:Delay` | false | When true, introduces an artificial response delay |
| `FakeAts:DelaySeconds` | 2 | Length of the artificial delay |
| `FakeAts:CompanyName` | "Pendulum" | Company name substituted into job descriptions |
| `FakeAts:OmitLocationPoints` | false | When true, strips coordinates from the **random** generated locations (City/Region/Country only) so the geocoding integration has missing points to fill in. Demos keep their points. See below. |

### Exercising geocoding against the mock

The mock normally supplies a lat/lng for every location, so the geocoding integration (`GeocodeMissingPointsAsync`, which only fills in *missing* points) never fires. To test geocoding end-to-end, set `FakeAts:OmitLocationPoints = true` **and** enable geocoding (`Google:Enabled = true` with a `Google:GeocodingApiKey` — see `Ph.Geocoding`). The random vacancies' points are then stripped at generation time and the import geocodes each location from its City/Region/Country.

The hand-curated demo vacancies are **not** stripped — they always retain their hardcoded coordinates (the same protection they get from the drift simulator), so demos stay stable for front-end testing.

## Demo Vacancies for Testing

These are the best ones for front-end testing:

- `r00407` - Engineering full form: API validation, helper text, placeholder, conditional consent, cover letter, all screening control types.
- `r00405-3` - Leadership full form: HTML field description plus all screening control types.
- `conv-custsup576x` - Customer support full form: default value and conditional weekend consent.
- `conv-medassxa362` - Healthcare full form: API validation plus compliance-style consent.
- `conv-storexyman362` - Retail full form: travel, skills, seasonal consent.
- `mjg2mtywmde4j` - No screening questions, good for testing the empty screening path.

Also useful:

`R-00462` - Engineering full form on the “edited” software engineer demo job.
`conv-softengxy123` - Engineering full form on a Beamery Convert-style demo job.
`conv-custsup576x` - full form, no cover letter, default value plus conditional consent.

For API validation testing, use a field with `apiValidation` and enter fail; the mock validator returns an invalid response.
