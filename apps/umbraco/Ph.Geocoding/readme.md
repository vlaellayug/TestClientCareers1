# Google Geocoding Service

This uses the **Google Geocoding API v4** as documented at https://developers.google.com/maps/documentation/geocoding/geocoding

It performs server-side geocoding, so can take an address string and return the latitude and longitude for that address. The intended use is geocoding job locations during an ATS import when the ATS supplies addresses but no coordinates.

It is a **special-case, opt-in feature**: it is **off by default** and most integrations never use it. See [Enabling geocoding](#enabling-geocoding) below.

The v4 API differs from the legacy web service: requests go to the dedicated `geocode.googleapis.com` host, the address is passed as a URL path segment, the API key is sent in the `X-Goog-Api-Key` header, and the response uses HTTP status codes (there is no `status` field) with camelCase fields (`location.latitude` / `location.longitude`). See the [migration guide](https://developers.google.com/maps/documentation/geocoding/geocoding-v4-migrate).

## Configuration

Configuration is bound to the shared `Google` section (within `PhCreative` in `appSettings.json`) via `GoogleApiConfig`:

    "Google": {
      "MapsApiKey": "AIzxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
      "Enabled": true,
      "GeocodingApiKey": "AIzxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
    }

| Key | Type | Default | Purpose |
|-----|------|---------|---------|
| `Enabled` | bool | `false` | Master switch for geocoding. Must be `true` for any geocoding to happen. Off by default because most sites don't need it. |
| `GeocodingApiKey` | string | `""` | The Google Cloud API key used for the Geocoding API. Sent in the `X-Goog-Api-Key` header. **Separate** from `MapsApiKey` (which is the browser Maps/Places key and is not used here). |
| `MapsApiKey` | string | `""` | The Maps/Places key used elsewhere in the app. Listed here only because it shares the `Google` section — geocoding does not use it. |
| `ConsecutiveFailureThreshold` | int | `5` | Circuit breaker: after this many consecutive geocode failures the service stops attempting for the rest of the run. A single success resets the count. Set to `0` to disable. |

There is **no** `ApiBaseUri` setting — the v4 host (`https://geocode.googleapis.com/`) is built into `GoogleApiConfig` and is not configurable.

### Derived state

`GoogleApiConfig` exposes two computed properties the service uses to decide whether to run:

- **`IsAvailable`** = `Enabled && GeocodingApiKey` is non-blank. Geocoding only happens when this is `true`.
- **`IsEnabledButUnconfigured`** = `Enabled` is `true` but the key is blank. This is a misconfiguration: the service logs a **one-time warning** and then behaves as if disabled (no API calls). This makes "I turned it on but forgot the key" visible in the logs without spamming a warning per address.

So there are three states:

| `Enabled` | Key set | Behaviour |
|-----------|---------|-----------|
| `false` | — | Off. Silent. `IsAvailable == false`. |
| `true` | no | Off, but logs a one-time warning. `IsAvailable == false`, `IsEnabledButUnconfigured == true`. |
| `true` | yes | **Active.** `IsAvailable == true`. |

### API key restrictions (important)

Because this is **server-side**, the key must not use an HTTP-referrer restriction (server calls send no `Referer` and would be rejected with `403 API_KEY_HTTP_REFERRER_BLOCKED`). Restrict the key by **API** (Geocoding API only) and, if the deploy host has a stable egress IP, by **IP address**. A 403 from Google is almost always a key restriction, not a code problem.

## Usage

`IGeocodingService` is registered globally by `GoogleComposer`, so it can be injected anywhere. The gated entry point is `GeocodeIfAvailableAsync`, which:

- returns an empty response (no API call) when geocoding is not available;
- **lazily loads the cache on first use** — callers do not need to call `LoadCache` first;
- otherwise geocodes the address (via the cache) and returns the coordinate.

```csharp
var result = await geocodingService.GeocodeIfAvailableAsync(address, cancellationToken);

if (result.HasData)
{
    // result.Model.Latitude / result.Model.Longitude / result.Model.Address
}
```

`IsAvailable` is also exposed directly so callers can skip building address strings entirely when geocoding is off.

> For wiring this into an ATS import (the primary use case), do **not** call the service directly — use the `GeocodeMissingPointsAsync` helper in `Ph.Import.Ats/Geocoding/`, which keeps `Ph.Geocoding` free of any job/search-model dependency. See `Ph.Import.Ats/AGENTS.md` ("Geocoding") for the two-line opt-in and the `FakeAts` worked example.

`GetLocationFromAddress` is the ungated, lower-level method — it always attempts the API call (subject to the cache) regardless of `IsAvailable`. Prefer `GeocodeIfAvailableAsync` unless you have a specific reason to bypass the gate.

## Failure handling

- **A single address fails** (no result, or an API error): the response comes back with no model and a `Danger` alert describing why. The error is also logged. The `GeocodeMissingPointsAsync` import helper turns this into a **Warning** on the import (so it shows in the log and the live feed) and leaves that location's point null — a missing coordinate is recoverable, so it does **not** fail the import.
- **The service is down or misconfigured** (every request fails): a **circuit breaker** trips after `ConsecutiveFailureThreshold` (default 5) consecutive failures. Once open, no further geocoding is attempted for the rest of the run — so a dead service costs ~5 failed calls, not one per location. A single success resets the counter. `IsCircuitOpen` exposes the state, and the import helper emits a Warning when it trips.
- **Cache hits never count** toward the breaker (they don't touch the API), and an empty/blank address is rejected before any call.

## Geocoding Cache

To minimise API usage the system uses a file-based JSON cache that caches responses from the API for each distinct address. This is designed with the idea that many jobs will share the same location and there won't be a huge number of variants.

The cache file lives under **`PhData/GeoCache/geocodingCache.json`**.

**Lifecycle during an import:**

- **Load** is automatic — the first `GeocodeIfAvailableAsync` call loads the cache from disk once (subsequent calls and concurrent locations reuse it). You do not need to call `LoadCache`.
- **Save** must be triggered once when the import finishes, so new entries are persisted. The opting-in import service does this with a single hook:

      this.OnImportFinishAsync += async (_, _) => await geocodingService.SaveCacheAsync();

  `SaveCacheAsync` is a no-op when nothing was geocoded, so it is safe to wire unconditionally.

### Cache-key normalisation

Cache keys are **normalised** (`AddressNormaliser.NormaliseForCacheKey`) so that addresses differing only in casing, whitespace, empty components (e.g. a missing postcode producing `", London, , UK"`), or Unicode form share a single entry — important for good cache hit rates across ATS data with inconsistent formatting. The normalisation applies to the cache key only; the original (trimmed) address is what gets sent to Google. An address with no meaningful content is rejected without a billed API call.

### Cache durability

Writes are atomic (serialise to a temp file, then replace) so an interrupted save cannot corrupt the live cache, and a corrupt cache file is detected on load and deleted so it self-heals rather than failing every subsequent run.

The cache can be cleared via the `Maintenance > Cache` dashboard.

### Full Example

Add to the constructor of your import service (e.g. `FakeJobImportService`) and handler for the `OnImportStartingAsync` event to announce that geocoding is active, and a handler for `OnImportFinishAsync` to save the cache:

```csharp
public class FakeJobImportService<N> : AzureImportService<N> where N : class, INewContent
{
    private readonly IGeocodingService geocodingService;

    public FakeJobImportService(IContentManagementService<AzureJob, N> managementService, ILogger<FakeJobImportService<N>> logger, ISiteMapXmlService<AzureJob> siteMapXmlService,
        ILookupGenerationService<AzureJob> lookupGenerationService, IDataRespositoryService<AzureJob> azureDataService, IOptions<ImportConfig> importConfig,
        IImportHubClientService hubClientService, IMailService mailService, AppCaches appCaches, IWebHostEnvironment webHostEnvironment, IOptionsMonitor<HostingSettings> hostingSettings,
        IEmailBuilder emailBuilder, ICacheManagementService<AzureJob> cacheManagementService, IImportLogService importLogService, IEventLookupGenerationService eventLookupGenerationService,
        IGeocodingService geocodingService)
        : base(managementService, logger, siteMapXmlService, lookupGenerationService, azureDataService, importConfig, hubClientService, mailService, appCaches, webHostEnvironment,
                hostingSettings, emailBuilder, cacheManagementService, importLogService, eventLookupGenerationService)
    {
        this.geocodingService = geocodingService ?? throw new ArgumentNullException(nameof(geocodingService));

        // Opt-in to geocoding: announce it at the start (so the log/live feed shows it's active) and
        // persist any cache entries accumulated during the import on finish. The cache is loaded lazily
        // on first use and the save is a no-op when geocoding is disabled.
        this.OnImportStartingAsync += AnnounceGeocodingAsync;
        this.OnImportFinishAsync += async (_, _) => await this.geocodingService.SaveCacheAsync();
    }

    private async Task AnnounceGeocodingAsync(object? sender, ImportEventArgs e)
    {
        if (!geocodingService.IsAvailable || e.Response is null)
        {
            return;
        }

        var alert = new AlertModel(AlertType.Info, "Geocoding is enabled - locations without coordinates will be geocoded during this import.");
        await e.Response.Result.Messages.AddAndLiveLogAsync(alert, logger, hubClientService);
    }
}
```

Add to the `UpdateContentWithAsync` method of your Content Mapper service (that maps ATS jobs to Azure jobs) to call the geocoding helper *after* mapping the locations but *before* calling the base method:

```csharp
public override async Task UpdateContentWithAsync(AzureJob job, FakeVacancy n, List<AlertModel> alerts)
{
    ArgumentNullException.ThrowIfNull(job);
    ArgumentNullException.ThrowIfNull(n);

    job.Description = n.Description;
    job.DisplayDate = n.CreateDate;
    job.UpdateDate = n.UpdateDate;
    job.ApplicationUrl = n.ApplicationUrl;
    job.ContractType = n.Type;
    job.Reference = n.Id.Length > 8 ? n.Id[..8] : n.Id;
    job.WorkPattern = n.WorkPattern;
    job.Division = n.Division;

    job.AdditionalDescription1 = n.AdditionalDescription;

    job.Teams = n.Teams.Select(t => new AzureJobTeam
    {
        Name = t.Name,
        SubTeam = t.SubTeam,
        Localizations =
        [
            new AzureJobTeamLocalization
            {
                Culture = SpanishCulture,
                Name = PrefixSpanish(t.Name),
                SubTeam = PrefixSpanish(t.SubTeam)
            }
        ]
    }).ToArray();

    job.Locations = n.Locations.Select(l => new AzureJobLocation
    {
        Identifier = l.City + ", " + l.Region,
        City = l.City,
        Country = l.Country,
        Region = l.Region,
        LocationPoint = l.Point != null
            ? GeographyPoint.Create(l.Point.Latitude, l.Point.Longitude)
            : null,
        Localizations =
        [
            new AzureJobLocationLocalization
            {
                Culture = SpanishCulture,
                City = PrefixSpanish(l.City),
                Region = PrefixSpanish(l.Region),
                Country = PrefixSpanish(l.Country)
            }
        ]
    }).ToArray();

    // Pass through the mock screening question JSON so the Mock EasyApply form source can render it.
    job.QuestionsRaw = n.QuestionsRaw;

    // Geocode any locations that don't already have a coordinate. This is a no-op unless geocoding
    // is enabled and configured (see GoogleApiConfig), so it is safe to call unconditionally. Any
    // per-location failures are reported as Warnings on the import via the alerts list. The default
    // overload builds the address from the location's components; pass a selector to customise it.
    await geocodingService.GeocodeMissingPointsAsync(job.Locations, alerts);

    // Remember to call base class to generate Ids and URLs.
    await base.UpdateContentWithAsync(job, n, alerts);
}
```

## Google Docs

https://developers.google.com/maps/documentation/geocoding

## Troubleshooting

- **No geocoding happening**: check the logs for the one-time warning about geocoding being enabled but unconfigured. If you see that, set the `GeocodingApiKey` correctly. If not, check that `Enabled` is `true` and the key is set, and that the import service is calling `GeocodeMissingPointsAsync`.

- **API errors**: check the logs for error messages from the geocoding service. Common issues include invalid API key, key restrictions, or exceeding quota. The error message from Google should indicate the problem (e.g. `403 API_KEY_INVALID` or `403 API_KEY_HTTP_REFERRER_BLOCKED`).

- **Circuit breaker tripping**: if you see a warning about the circuit breaker opening, check the preceding errors to identify the root cause (often an API key issue). The breaker trips after 5 consecutive failures by default to prevent spamming errors for every location. Fix the underlying issue and it will reset on the next success.

- **Cache issues**: if geocoding results are not being cached or the cache is not being hit, check that the cache file (`PhData/GeoCache/geocodingCache.json`) is being created and updated. If the jobs are being geocoded but there is no cache check you have implemented the ATS service `AzureImportService<N> ` and that `SaveCacheAsync` call on import finish, so new entries are not being persisted. 

- **Get API Key**: See https://developers.google.com/maps/documentation/geocoding/get-api-key-v4?setupProd=configure