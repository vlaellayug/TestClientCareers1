---
name: geocode-ats
description: Wire the optional geocoding feature into an existing ATS integration in the Happydance Umbraco backend, so job locations without coordinates are geocoded during import. Edits the ATS's content mapper (to geocode missing points) and import service (to announce geocoding and save the cache), following the FakeAts worked example. Use when the user says things like "geocode-ats FakeAts", "add geocoding to {Ats}", "wire geocoding into the {Ats} import", or "/geocode-ats Greenhouse".
---

# Add Geocoding to an ATS Integration

This skill opts an existing ATS integration into the **geocoding** feature: during import, any job location that has no coordinate gets a lat/lng resolved from its address via `IGeocodingService`. It is a small, additive change to **two existing files** in `apps/umbraco/Ph.Import.Ats/{Ats}/` — it does **not** create a new project.

Geocoding is a special-case, opt-in feature. Most integrations don't need it — only wire it in when the ATS supplies addresses but not coordinates.

## Authoritative references in the repo (read before editing)

These are the source of truth — do not invent shapes:

- `apps/umbraco/Ph.Import.Ats/AGENTS.md` → the **"Geocoding (optional, special-case)"** section: the canonical two-step opt-in and the design rules.
- `apps/umbraco/Ph.Import.Ats/FakeAts/FakeJobContentMapperService.cs` → the worked example of the **mapper** change (the geocode call).
- `apps/umbraco/Ph.Import.Ats/FakeAts/FakeJobImportService.cs` → the worked example of the **import service** change (announce + save).
- `apps/umbraco/Ph.Import.Ats/Geocoding/GeocodingExtensions.cs` → the `GeocodeMissingPointsAsync` helper that does the work (the only place the Azure job model meets the geocoder).
- `apps/umbraco/Ph.Geocoding/Services/IGeocodingService.cs` → the current service surface (method names; note the `Async` suffixes).
- `apps/umbraco/Ph.Geocoding/README.md` → config, the enable/availability gate, failure handling, and the circuit breaker.

Always re-read `IGeocodingService.cs` and `GeocodingExtensions.cs` before editing — method names have changed during development (e.g. `SaveCacheAsync`), so match whatever is on disk now rather than the snippets below.

## Input

The ATS name in PascalCase, e.g. `Greenhouse`, `FakeAts`, `Lever`. Accept it from `/geocode-ats {Ats}` or the user's phrasing. If missing, ask which ATS.

## Preconditions to verify (then stop and report if unmet)

1. The folder `apps/umbraco/Ph.Import.Ats/{Ats}/` exists.
2. It contains a content mapper (`{Ats}ContentMapperService.cs` or similar) extending `AzureContentMapperBase<AzureJob, …>`, and an import service (`{Ats}ImportService.cs` or similar) extending `AzureImportService<…>`.
3. `Ph.Import.Ats.csproj` references `Ph.Geocoding` (it should already — added when the feature landed). If not, add `<ProjectReference Include="..\Ph.Geocoding\Ph.Geocoding.csproj" />`.

GTS-backed integrations use a different base (`GtsContentMapperBase` / `GtsImportService`) and a different sortable-point story — this skill targets **AzureSearch** integrations. If the ATS is GTS-only, stop and tell the user the helper would need a GTS equivalent first.

If the chosen ATS already injects `IGeocodingService` in its mapper, it's likely already wired — report that and stop rather than double-wiring.

## What to change

### 1. Content mapper — geocode missing points

In `{Ats}ContentMapperService.cs`:

- Add usings: `using Ph.Geocoding.Services;` and `using Ph.Import.Ats.Geocoding;`.
- Inject `IGeocodingService` via the constructor and store it in a `private readonly` field. Keep the existing base-constructor call intact (mappers extend `AzureContentMapperBase`, whose ctor takes `IUrlGenerator<AzureJob>` + `IValidIdentifierService` — add the geocoding param alongside, don't remove anything).
- **After** `content.Locations` (a.k.a. `job.Locations`) is populated, and **before** the `base.UpdateContentWithAsync(...)` call, add the geocode call. Prefer the **default overload**, which builds the address from the location's components (skipping blanks, postcode next to region) via `GeocodingExtensions.BuildAddress`:

  ```csharp
  await geocodingService.GeocodeMissingPointsAsync(content.Locations, alerts);
  ```

  Only use the **selector overload** if this ATS needs a bespoke format (e.g. a field the default builder ignores, or a different ordering):

  ```csharp
  await geocodingService.GeocodeMissingPointsAsync(
      content.Locations,
      location => $"{location.City}, {location.Region}, {location.Country}",
      alerts);
  ```

  The default builder uses `Address`, `City`, `Region`+`PostalCode`, `Country` — good for coarse job locations. A better address → better geocoding and cache hits.

- **Make the method async.** Most mappers are written as `public override Task UpdateContentWithAsync(...)` ending in `return Task.CompletedTask;`. Convert to:
  - signature → `public override async Task UpdateContentWithAsync(...)`
  - the trailing `base.UpdateContentWithAsync(content, job, alerts); return Task.CompletedTask;` → `await base.UpdateContentWithAsync(content, job, alerts);` (drop the `return Task.CompletedTask;`).
  - if the method `return`s a `Task` from elsewhere, await it instead.

Do **not** set `PrimaryLocationPoint` here — `AzureContentMapperBase` already mirrors the first location's point onto the sortable `PrimaryLocationPoint` for every job, so geocoding the locations is sufficient.

### 2. Import service — announce + save the cache

In `{Ats}ImportService.cs`:

- Add usings (only those not already present): `using Ph.BasePackage.Models;`, `using Ph.Geocoding.Services;`, `using Ph.Import.Core.Models;`, `using Ph.SignalR;`.
- Inject `IGeocodingService` via the constructor (append the param; pass the existing args straight to `base(...)` unchanged) and store it in a field.
- In the constructor body, register the start/finish hooks:

  ```csharp
  this.OnImportStartingAsync += AnnounceGeocodingAsync;
  this.OnImportFinishAsync += async (_, _) => await this.geocodingService.SaveCacheAsync();
  ```

- Add the announce handler (mirror `FakeJobImportService.AnnounceGeocodingAsync`):

  ```csharp
  private async Task AnnounceGeocodingAsync(object? sender, ImportEventArgs e)
  {
      if (!geocodingService.IsAvailable || e.Response is null)
      {
          return;
      }

      var alert = new AlertModel(AlertType.Info, "Geocoding is enabled - locations without coordinates will be geocoded during this import.");
      await e.Response.Result.Messages.AddAndLiveLogAsync(alert, logger, hubClientService);
  }
  ```

  `logger` and `hubClientService` are `protected` on `ImportServiceBase`, so they're in scope. Match the current method name on `IGeocodingService` for the save (`SaveCacheAsync` at time of writing).

### 3. Config (report, don't hard-enable)

Geocoding is gated by `GoogleApiConfig` — it only runs when `Google:Enabled` is `true` **and** `Google:GeocodingApiKey` is set. The wiring above is a no-op until both are set. Do **not** edit `appsettings*.json` (they're git-ignored / not-modify). Instead, tell the user to add, under the `PhCreative` section of `appsettings.Local.json`:

```jsonc
"Google": {
  "Enabled": true,
  "GeocodingApiKey": "<a server-side key: Geocoding API enabled, no HTTP-referrer restriction>"
}
```

(See `Ph.Geocoding/README.md` for the key-restriction gotcha — a referrer-restricted key returns 403 server-side.)

## DI note

No composer change is needed. `IGeocodingService` is registered globally by `Ph.Geocoding`'s `GoogleComposer`, so the mapper and import service resolve it automatically once they declare the constructor dependency.

## Verify

1. Build the touched project:
   `dotnet build apps/umbraco/Ph.Import.Ats/Ph.Import.Ats.csproj /nr:false`
   (Don't build the whole solution if the dev server is running — it locks `Ph.Umbraco.Web`'s DLLs. Build the single project instead.)
2. C# files must be **CRLF** (per the repo rule) — normalise the two edited files if your editor wrote LF.
3. If the ATS has a test project, add/extend a mapper test asserting that, given a location with no point and an available (mock) `IGeocodingService`, `LocationPoint` (and hence `PrimaryLocationPoint` after `base`) gets set. `Ph.Import.Tests/Geocoding/GeocodingExtensionsTests.cs` is a good reference for mocking `IGeocodingService`.

## Report back

Summarise: the two files changed, the address selector used, that geocoding stays off until `Google:Enabled` + key are configured, and how to exercise it (for FakeAts: also set `FakeAts:OmitLocationPoints = true`, since the mock otherwise supplies every coordinate — see `Ph.Ats.MockAts/AGENTS.md`).
