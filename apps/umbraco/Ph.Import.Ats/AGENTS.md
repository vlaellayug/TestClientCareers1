# AGENTS.md

## What This Project Does

`Ph.Import.Ats` is the **wiring layer** for ATS integrations. It bridges ATS API projects, search-service projects, and provider-specific EasyApply services together using reflection-driven dependency injection composition. It exposes a single HTTP endpoint (`/Umbraco/Surface/JobImport/RunImport`) that triggers the full import pipeline for whatever ATS + search service combination is configured.

## Architecture

### Provider Selection (Reflection at Startup)

The core mechanism: `AtsProviderComposer` and `IndexProviderComposer` read `Import:AtsProvider` and `Import:IndexProvider` from `appsettings.json` at startup, then use reflection to find and call `Compose()` on all `IAtsProviderComposer` / `IIndexProviderComposer` implementations whose `[AtsProvider]` and `[IndexProvider]` attributes match.

```
appsettings.json → AtsProviderComposer reflects → finds [AtsProvider("Workday")][IndexProvider(AzureSearch)] → calls WorkdayComposer.Compose()
                 → IndexProviderComposer reflects → finds AzureComposerCommon → calls AzureComposerCommon.Compose()
```

Composition ordering is enforced via `[ComposeBefore]`:
1. `ComposerCommon` — universal services (always runs first)
2. `AzureComposerCommon` / `GtsComposerCommon` — index-provider services
3. `{ATS}Composer` — ATS-specific services

### Adding a New ATS Integration

Create a folder (e.g., `MyAts/`) containing:

- `MyAtsComposer.cs` — implements `IAtsProviderComposer`, decorated with `[AtsProvider("MyAts")]` and optionally `[IndexProvider(IndexProviderType.AzureSearch)]`
- `MyAtsVacancyService.cs` — implements `IExternalDataService<MyAtsJob>` (fetches jobs from ATS API)
- `MyAtsContentMapperService.cs` — implements `IContentMapperService<AzureJob, MyAtsJob>` (transforms ATS model → search model)
- `MyAtsManagementService.cs` — implements `IContentManagementService<...>` (CRUD in search service)
- `MyAtsImportService.cs` — implements `IImportService<...>` (orchestrates the flow)
- `MyAtsLookupGenerationService.cs` — implements `ILookupGenerationService<...>` (generates filter metadata)
- `EasyApply/` — optional provider-specific EasyApply source and DI wiring helpers, when the provider supports generic application forms

No changes to any existing file are needed. Set `Import:AtsProvider = "MyAts"` in `appsettings.json`.

### Default Services

`DefaultServices/` contains no-op stubs (`DefaultAtsConfigService`, `DefaultJobJsonService`, etc.) registered by `ComposerCommon`. ATS composers override these with real implementations using `TryAddTransient<>` / `AddUnique<>` — the DI registration order is what makes overriding work.

### Geocoding (optional, special-case)

Most integrations do **not** geocode — only enable it when an ATS supplies addresses but no coordinates. Geocoding is gated by `GoogleApiConfig` (in `Ph.Geocoding`): it runs only when `Google:Enabled` is `true` **and** `Google:GeocodingApiKey` is set. If enabled without a key it logs a one-time warning and stays off. `IGeocodingService` is registered globally by `Ph.Geocoding`'s composer, so no DI wiring is needed per ATS.

To opt an integration in (see `FakeAts` for the worked example), two one-liners:

1. **In the content mapper** — after building `job.Locations`, call the `Geocoding/GeocodingExtensions` helper, passing the `alerts` list so failures surface on the import. The default overload builds the address from the location's components (`BuildAddress`):
   ```csharp
   await geocodingService.GeocodeMissingPointsAsync(job.Locations, alerts);
   ```
   Pass a selector overload only when an ATS needs a bespoke address format: `GeocodeMissingPointsAsync(job.Locations, l => $"...", alerts)`. Only locations missing a `LocationPoint` are geocoded; the call is a no-op when geocoding is unavailable or the circuit breaker has tripped. Per-location failures are added to `alerts` as **Warnings** (they don't fail the import).
2. **In the import service** — announce geocoding at the start and persist the cache once on finish:
   ```csharp
   this.OnImportStartingAsync += async (_, e) => { if (geocodingService.IsAvailable && e.Response is not null)
       await e.Response.Result.Messages.AddAndLiveLogAsync(new AlertModel(AlertType.Info, "Geocoding is enabled..."), logger, hubClientService); };
   this.OnImportFinishAsync += async (_, _) => await geocodingService.SaveCache();
   ```
   The start signal records in the import log + live feed that geocoding ran. The cache loads itself lazily on first use (no load wiring needed) and lives under `PhData/GeoCache`.

`PrimaryLocationPoint` (the single sortable coordinate Azure orders by) is set automatically in `AzureContentMapperBase` from the first location, so geocoding the locations is enough — no extra mapper code. `GeocodingExtensions` (in `Geocoding/`) is the only place the Azure job model meets the geocoder — `Ph.Geocoding` itself stays provider-neutral.

`FakeAts` is wired up as the worked example (`FakeJobContentMapperService` + `FakeJobImportService`). To exercise it against the mock — which otherwise supplies every coordinate — set `FakeAts:OmitLocationPoints = true` (see `Ph.Ats.MockAts/AGENTS.md`).

### Supported Combinations

| ATS | Azure Search | GTS |
|-----|-------------|-----|
| Workday | `Workday/` | `WorkdayGts/` |
| WorkdayDirect | `WorkdayDirect/` | — |
| Greenhouse | `Greenhouse/` | — |
| Lever | `Lever/` | — |
| SmartRecruiters (Postings API) | `SmartRecruiters/Posting/` | — |
| SmartRecruiters (Jobs API) | `SmartRecruiters/JobsApi/` | — |
| SuccessFactors | `SuccessFactors/` | — |
| FakeAts (testing) | `FakeAts/` | `FakeAtsGts/` |
| CompositeAts (multi-source demo) | `CompositeAts/` | — |

- `FakeAts` is a mock ATS used for testing. Its EasyApply provider adapter, form builder, and form source are wired up by `FakeImportComposer` here alongside the import-side services and the `IIntegrationInfoService`.

### Key Config Options

```json
"Import": {
    "AtsProvider": "FakeAts",
    "IndexProvider": "AzureSearch",
    "RunKey": "<db>",
    "IdUrlPosition": 3,
    "MinExpectedJobs": 1,
    "AllowZeroJobs": false,
    "ErrorEmailAddress": "..."
}
```

`IdUrlPosition`: 3 for multilingual sites (URL has `/en/` segment), 2 for mono-lingual.  
`RunKey`: Must match what's passed to the endpoint; returns 401 if not.  
`MinExpectedJobs`: Import is halted if fewer jobs than this are returned from the ATS.

## Trigger

Import is triggered by passing run key into `Controllers.JobImportController.RunImport()`. Usually triggered by cron scheduler but can be run manually.

## Related Projects

- **`Ph.Import.Core`** — All composing interfaces (`IAtsProviderComposer`, `IIndexProviderComposer`, attributes) and service interfaces (`IImportRunner`, `IExternalDataService<>`, `IContentMapperService<>`, etc.)
- **`Ph.Azure.Import`** — `AzureImportRunner` and Azure-specific services; registered by `AzureComposerCommon`
- **`Ph.Gts.Import`** — `GtsImportRunner` and GTS-specific services; registered by `GtsComposerCommon`
- **`Ph.Ats.*`** — Individual ATS API clients and models (referenced by the composer folders here)
- **`Ph.EasyApply` / `Ph.EasyApply.Abstractions`** — Generic application orchestration and contracts; provider-specific EasyApply registrations live here in `Ph.Import.Ats`
- **`Ph.Import.Tests`** — MSTest project for import pipeline tests
