# AGENTS.md

Integration with the [iCIMS](https://developer.icims.com/) ATS — REST API, OAuth 2.0 client-credentials auth, summary-skip-aware job fetch.

This file is code-oriented. Read it before touching auth, the fetch pipeline, the content mapper, or the field set.

## What Matters Here

- **`IcimsConfig`** — the only configuration entry point. Holds `CustomerId`, OAuth credentials, fetch tuning knobs, the `JobDetailFields` list, and the per-tenant `FieldMap` (job-category / family / sub-family ids). `GetEffectiveJobDetailFields()` concatenates the two for the `fields=` query parameter.
- **`HttpRest`**
  - `IcimsOAuthTokenService` — POSTs JSON `{ client_id, client_secret, audience, grant_type: "client_credentials" }` to `OAuth.OAuthUrl`. Caches the bearer for `expires_in − 120s`, semaphore-guarded against thundering herd. Extends `Ph.Rest.OAuthTokenServiceBase`.
  - `IcimsRestClient` — extends `RestClientBase`, attaches the bearer via `IcimsOAuthTokenService`.
- **`Models`**
  - `IcimsJobSearchResponse` / `IcimsJobSearchResult` — list-call DTOs (lightweight `id`, `portalUrl`, `self`, `updatedDate`).
  - `IcimsJob` — full requisition DTO. C#-friendly property names, with `[JsonPropertyName]` preserving the iCIMS field IDs for tenant-stable fields (`field28113`, `field28220`, etc). The three tenant-variant job-family taxonomy fields (`JobCategory`, `JobFamily`, `SubJobFamily`) are not bound by name; they're populated post-fetch via `[JsonExtensionData]` (`ExtraFields`) using the ids in `IcimsConfig.FieldMap`.
  - `IcimsListNode`, `IcimsPersonRef`, `IcimsCompanyRef`, `IcimsJobLocation`, `IcimsAdditionalLocation`, `IcimsLink`, `IcimsAddress`, `IcimsAddressLocale` — supporting shapes.
  - `AccessTokenResponse` — OAuth token response DTO.
- **`Services`**
  - `IcimsJobBoardService` — implements `IIcimsJobBoardService` + `IJobJsonService` + `IAtsConfigService` + `IRawAtsResponseService`. Owns the two-pass fetch, concurrency throttling, and the address resolution cache.

## OAuth

- Token endpoint: `https://login.icims.com/oauth/token` (configurable via `OAuth.OAuthUrl`).
- Grant type: `client_credentials`.
- Audience: `https://api.icims.com/v1/` (configurable via `OAuth.Audience`).
- The request body is **JSON**, not form-urlencoded — different from SuccessFactors.
- Token TTL is 24h (`expires_in: 86400`); we cache for TTL minus a 2-minute skew buffer.
- Cache key: `HD:IcimsOAuthIntegrationToken:{CustomerId}:{ClientId}`.

## Job Fetch — Summary-Skip Aware

The iCIMS API doesn't expose full job records on a single endpoint, so:

1. **List** — `GET {Base_URL}/search/portals/{Portal}` returns lightweight search results (`id`, `portalUrl`, `updatedDate`). Portal slug defaults to `Careers`.
2. **Detail fan-out** — for each search result, `GET {Base_URL}/jobs/{id}?fields={JobDetailFields}` returns the full requisition.

`{Base_URL}` is derived as `https://api.icims.com/customers/{CustomerId}` unless `ApiBaseUriOverride` is set.

The default fallback remains full two-pass fetch. For normal scheduled imports, `Ph.Import.Ats/Icims/IcimsVacancyService` also implements `IExternalDataWithSignals<IcimsJob>`:

- `GetSummariesAsync()` projects the portal list to `JobChangeSignal(id, updatedDate)`.
- `GetDetailsAsync(ids)` calls `IIcimsJobBoardService.GetJobsByIdsAsync()` so only changed, new, or timestampless jobs fetch full detail.
- `IcimsImportCapabilitiesService.SupportsSummarySkip` tells the dashboard/pipeline that the fast mode is meaningful for iCIMS.

The shared import pipeline bypasses summary-skip for force updates, full-refresh windows, disabled `Import:EnableFastImport`, providers without signal support, or summaries with no usable source timestamp.

Fan-out is bounded by `IcimsConfig.MaxConcurrentRequests` (default 5) via a `SemaphoreSlim`. Progress alerts are reported every ~10% (clamped between 1 and 25 jobs). `MaxJobsToFetch` caps the number of jobs processed on the full-fetch path — leave null/0 in production.

After detail fan-out, the service runs an **address resolution pass** (see below) before returning.

The `portalUrl` from the list response is copied onto `IcimsJob.PortalUrl` post-fetch so the mapper can use it for `ApplicationUrl` (the detail endpoint doesn't return it).

## Address Resolution + Per-Run Cache

iCIMS surfaces `joblocation` and `additionallocations.location` entries as `{ companyid, address (URL), id, value }`. The combined `value` string is unreliable to parse (`"20002 - Mexico City - Colonia Cuauhtémoc, Mexico City, México 06500 Mexico"`), so we fetch the structured record:

```
GET {Base_URL}/companies/{companyId}/fields/addresses/{addressId}
→ { addressstreet1, addressstreet2, addresscity, addresszip, addressstate, addresscountry }
```

`IcimsJobBoardService` holds a `ConcurrentDictionary<(long CompanyId, long AddressId), Task<IcimsAddress?>>`. The cached value is the in-flight `Task`, so concurrent callers for the same key dedupe automatically. Cache is scoped to the service instance (lives one import run).

`ResolveLocationAddressesAsync` collects every unique `(companyId, addressId)` pair across all jobs' primary + additional locations, fans out the lookups bounded by the same semaphore, then stamps `IcimsJobLocation.Resolved` on every location instance that referenced each key. The content mapper prefers `Resolved` over parsing `value`.

## Content Mapping

`Ph.Import.Ats/Icims/IcimsContentMapperService` populates `AzureJob` from `IcimsJob`. It also strips iCIMS's `"{id} - {label}"` prefix from list-node values via `StripIcimsIdPrefix` (e.g. `"156779 - MX Credit & Credit Risk"` → `"MX Credit & Credit Risk"`).

### Field Map

| iCIMS field (JSON) | `IcimsJob` property | AzureJob field |
|---|---|---|
| `id` | `Id` / `Identifier` | (key) |
| `jobid` | `JobIdRef` | `Reference`, `AdditionalText` |
| `jobtitle` | `JobTitle` / `Title` | `Title` |
| `updateddate` | `UpdatedDate` | `DisplayDate` and `SourceUpdatedAt` (parsed as `"yyyy-MM-dd hh:mm tt"` UTC) |
| `overview` | `OverviewHtml` | `Description`, `Summary` (first non-empty source) |
| `field28380` | `AboutCompanyHtml` | `AdditionalDescription1` |
| `responsibilities` | `ResponsibilitiesHtml` | `AdditionalDescription2` |
| `qualifications` | `QualificationsHtml` | `AdditionalDescription3` |
| `field28408` | `PerksHtml` | `AdditionalDescription4` |
| `field28433` | `EeoStatementHtml` | `AdditionalDescription5` |
| `field28220` | `EmployeeClass` | `EmploymentType` (with `positiontype` fallback) |
| `positiontype` | `PositionType` | `EmploymentType` fallback |
| `hiretype` | `HireType` | `ContractType` |
| `field28224` | `JobType` | `WorkPattern` |
| `field29281` | `BackgroundCheckRequired` | `BackgroundCheckRequired` |
| `field30761` | `ApdataPunchControl` | `ApdataPunchControl` |
| `field30762` | `ApdataTimeSheetEligible` | `ApdataTimeSheetEligible` |
| `field30765` | `ApdataWorkHours` | `ApdataWorkHours` |
| `field30768` | `ApdataMonthlyWorkload` | `ApdataMonthlyWorkload` |
| `positionlevel` | `PositionLevel` | `ExperienceLevel` |
| `field28113` | `LegalEntity` | `Company` (`.Value` only) |
| `field28317` | `HierarchyT4` | `Division` (with T2 fallback), team `Name` fallback |
| `field28124` | `HierarchyT2` | `Division` fallback, team `Name` fallback |
| `field29772` | `HierarchyT5` | team `SubTeam` fallback |
| `field29773` | `HierarchyT6` | team `SubTeam` fallback |
| `FieldMap.JobCategory` (sandbox `field31015`, prod `field31116`) | `JobCategory` | team `Name` (preferred), `AdditionalText` |
| `FieldMap.JobFamily` (sandbox `field31016`, prod `field31117`) | `JobFamily` | team `SubTeam` (preferred), `AdditionalText` |
| `FieldMap.SubJobFamily` (sandbox `field31017`, prod `field31118`) | `SubJobFamily` | `AdditionalText` |
| `joblocation` | `JobLocation` | `Locations[0]` (resolved address preferred) |
| `additionallocations` | `AdditionalLocations` | `Locations[1..]` (resolved address preferred) |
| `externalid` | `ExternalId` | `AdditionalText` |
| `jobtype` | `FlsaStatus` | `AdditionalText` |
| `field31030` | `RequisitionId` | `AdditionalText` |
| `hiringmanager` | `HiringManager` | `AdditionalText` (`.Value` only) |
| `recruiter` | `Recruiter` | `AdditionalText` (`.Value` only) |
| portalUrl (carried from list response) | `PortalUrl` | `ApplicationUrl` |

### Fetched But Currently Unmapped

These are in `JobDetailFields` and parsed into `IcimsJob` but **never written to `AzureJob`**:

- **Status / admin** — `folder`, `replacing`, `department` (confidential-hiring flag).
- **Hierarchy T0, T1, T3** — `field28122`, `field28123`, `field28125` (international group, country, sub-division).
- **Stakeholders** — `field28564` (secondary HM), `secondaryrecruiter`, `field28314` (local HRBP), `field30453` (head HRBP), `field28396` (TA coordinator), `field28516` (sourcer).
- **Misc sandbox catch-alls** — `field28311`, `field28143`, `field28308`, `field31031` (link to update).
- **Links** — HATEOAS `self` link.

When mapping new fields, prefer adding them as structured properties on `AzureJob` (filterable / facetable) over stuffing them into `AdditionalText`. If a field is genuinely unused, trim it from `PhCreative:Icims:JobDetailFields` in `appsettings.json` to shrink the payload — there's no benefit to fetching it.

### Sandbox vs Production Field IDs

DiDi's production tenant uses different field IDs for the job-family taxonomy:

| Concept | Sandbox | Production |
|---|---|---|
| Job category | `field31015` | `field31116` |
| Job family | `field31016` | `field31117` |
| Sub job family | `field31017` | `field31118` |

These ids are configured via `IcimsConfig.FieldMap` (section `PhCreative:Icims:FieldMap` in `appsettings.{Environment}.json`) — defaults match sandbox, and `appsettings.Production.json` overrides them to the production ids. At fetch time:

1. `IcimsConfig.GetEffectiveJobDetailFields()` appends the configured ids to `JobDetailFields` (deduplicated) so the `GET /jobs/{id}?fields=...` request asks for the correct tenant-specific fields.
2. `IcimsJob.ExtraFields` (a `[JsonExtensionData]` catch-all) captures whichever id the tenant actually returns.
3. `IcimsJobBoardService.ResolveTenantFieldMap` copies those values onto the strongly-typed `JobCategory` / `JobFamily` / `SubJobFamily` properties before the content mapper runs.

Do **not** re-add `[JsonPropertyName("field31015")]` etc. to these properties — that would re-hardcode the sandbox shape and break the production override. If a future tenant has yet another set of ids, just extend `FieldMap` in config; no code change required.

## Dependency Injection

Wired in [`Ph.Import.Ats/Icims/IcimsComposer.cs`](../Ph.Import.Ats/Icims/IcimsComposer.cs):

- `IcimsOAuthTokenService` is registered as a **singleton** so its in-memory token cache survives across scopes.
- `IcimsRestClient` is registered via `AddHttpClient<>` with the standard retry policy + compression handler.
- `IcimsJobBoardService` is scoped — the address-resolution cache lives per import run.
- `IcimsImportCapabilitiesService` advertises summary-skip support because the portal list exposes `updatedDate`.
- `IcimsJobBoardService` is registered against `IJobJsonService`, `IAtsConfigService`, `IRawAtsResponseService` via `AddUnique<>` so dashboard tooling can introspect.

## Agent Guidance

- **Don't add a second auth path.** OAuth client-credentials is the only supported scheme. The old API-key scaffold has been removed; don't reintroduce `IApiKeyConfig`.
- **Don't bypass the address cache.** Always fetch addresses via `IIcimsJobBoardService.GetAddressAsync` so the per-run dedupe works. If you need cross-run caching, layer it inside the service — don't introduce a separate `IMemoryCache` consumer.
- **Don't parse `joblocation.value` for new fields.** The resolved `IcimsAddress` is the authoritative source. The fallback parser exists only for cases where the address lookup failed.
- **Field IDs are tenant-specific.** When porting to a new iCIMS customer, expect the sandbox/production split (and any custom field renames) to require a config or DTO update. Don't hardcode tenant assumptions in the mapper.
- **`StripIcimsIdPrefix` is conservative.** It only strips `"<digits> - "`. Don't loosen it — values like `"C7"` (position level) or descriptions that incidentally start with a number must survive untouched.
- **EasyApply is config-driven.** iCIMS doesn't expose a per-requisition questionnaire over the API, so the form schema is built from `IcimsEasyApplyConfig.ExtraFields.Sections[]` (see [`Config/IcimsEasyApplyConfig.cs`](Config/IcimsEasyApplyConfig.cs) and [`Config/IcimsSectionDefinition.cs`](Config/IcimsSectionDefinition.cs)). Each section owns its `Fields[]`; a section with a `Match[]` clause is conditional (predicates against the job's resolved `JobAttributes`). Sandbox/production differences in `IcimsField` ids are swapped via config, not code. When adding a new field, prefer extending the config schema over hardcoding it in the form builder or submission mapper. The reserved iCIMS person properties (`firstname`, `middlename`, `lastname`, `email`, `phones`, `folder`, `roles`, `externalid`) are routed to strongly-typed payload members — extras configured against them collide and are dropped with a warning, exactly like SuccessFactors' `ReservedSapFields` guard.
- **Demographics submit as flat strings.** DiDi's person schema (`GET /profiledefinitions/v1/person/schema`) types `gender`, `race`, `veteran`, `disability`, `age`, `field29517` (pronouns), the workforce-auth/sponsorship/former-employment Yes-No fields, and the retention-consent flag as `"type": "string"` — not relational listnodes. They're configured with `Wrap: "raw"` and inline `Options[]` that carry the label strings iCIMS expects (`"Female"`, `"Prefer not to say"`, etc.). If a future tenant exposes any of these as true listnodes, switch to `Wrap: "listNode"` and populate `Options[].Value` with the `C####` id.
- **Check the schema dumps in `Schema/` before adding a new field.** `Schema/PERSON_SCHEMA.md`, `JOB_SCHEMA.md`, `SOURCE_SCHEMA.md`, `SUBMITTAL_SCHEMA.md` hold the live DiDi-sandbox responses from `GET /profiledefinitions/v1/{person,job,source,submittal}/schema`. A property typed as `"type": "string"` ⇒ use `Wrap: "raw"`; `"type": "object"` with nested `id`/`value` ⇒ use `Wrap: "listNode"`. This replaces guesswork (and the old "Postman discovery pass" workflow) — consult the dumps first, then only hit the live API if the schema is silent on a field you need.
- **EasyApply submission is the four-step transaction from DiDi.md §9.** `IcimsApplicationProviderAdapter.SubmitAsync` orchestrates `GET /people/by-email` → `POST /people` → `PATCH /people/{id}/fields/resume/binary` → `POST /applicantworkflows`, with duplicate-email failover and "already applied" graceful handling. The binary PATCH bypasses `RestClientBase` (which is JSON-first) — it builds an `HttpRequestMessage` directly and attaches the bearer via `IcimsOAuthTokenService`. Don't reach for `RestClientBase.Patch<T>` for binary uploads.
- **Resume PATCH must be `multipart/form-data`.** DiDi's iCIMS tenants return HTTP 415 ("No operation matching request path") for a bare `application/octet-stream` body, even though the customer-supplied spec lists it as valid. `IcimsApplicationService.UploadResumeAsync` wraps the bytes in a `MultipartFormDataContent` with a single `form-data; name="file"; filename="..."` part whose inner `Content-Type` is `application/octet-stream`. Don't revert to a top-level `attachment` `Content-Disposition` — it 415s.

## Related Projects

- `Ph.Import.Ats/Icims/` — DI composer + import-pipeline wiring (vacancy service, content mapper, management/import/lookup services).
- `Ph.Rest` — `OAuthTokenServiceBase`, `RestClientBase`, `ResponseWrapper<T>`.
- `Ph.Jobs.Contracts` — `AzureJob` shape (mapper target).
