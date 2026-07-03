# Ph.Ats.Icims

Happydance integration with the [iCIMS](https://developer.icims.com/) ATS. Provides the REST client, OAuth 2.0 client-credentials authentication, typed DTOs and the job-board service used by the import pipeline.

**Easy Apply** for iCIMS is implemented via the four-step submission transaction described in [DiDi.md](DiDi.md) — see [Easy Apply](#easy-apply) below. The form is configuration driven, as iCIMS (at least this tenant) does not expose per-requisition questionnaires via the API. All fields are declared in `appsettings.json` and the form builder / submission mapper reference that single source of truth.

The DiDi integration features many custom fields that are not universally applicable, so this project is not intended to be a turnkey solution for other iCIMS customers. However, the REST client and OAuth service are reusable, and the field-mapping approach can be adapted to other schemas.

## Project layout

| Folder | Purpose |
|---|---|
| `HttpRest/` | `IcimsOAuthTokenService` (POST JSON to the iCIMS OAuth endpoint, caches the bearer in `IMemoryCache`) and `IcimsRestClient` (extends `RestClientBase`, attaches the bearer to every request) |
| `Models/` | DTOs for the iCIMS API: `IcimsJob`, `IcimsJobSearchResult`, `IcimsJobLocation`, `IcimsAddress`, `IcimsListNode`, `IcimsPersonRef`, `IcimsCompanyRef`, `AccessTokenResponse` |
| `Services/` | `IcimsJobBoardService` (portal list + full or targeted detail fetch, address resolution, per-run cache), `IcimsApplicationService` (Easy Apply REST surface — by-email lookup, create person, multipart resume PATCH, workflow POST), and `IcimsIntegrationChecksService` (back-office integration health checks) |
| `EasyApply/` | Provider adapter, form builder, and submission mapper for the generic Easy Apply pipeline. Drives the four-step submission transaction (identity lookup → create candidate → resume PATCH → workflow POST) against the iCIMS REST API. |
| `Config/` | `IcimsEasyApplyConfig` and the `ExtraFields` field map / conditional sections / validator. Hardcoded-by-config form schema — iCIMS doesn't expose per-requisition questionnaires, so the field list lives in `appsettings.json`. |
| `Schema/` | Reference dumps of DiDi's live sandbox schema from `GET /profiledefinitions/v1/{person,job,source,submittal}/schema`. Use these when adding a new field — they show whether each property is a flat string (`Wrap: "raw"`) or a relational ListNode (`Wrap: "listNode"`), so you don't have to guess. Not loaded at runtime; for human reference only. |

`IcimsConfig` is the single configuration entry point.

DI lives in `Ph.Import.Ats/Icims/IcimsComposer.cs`. The content mapper that translates `IcimsJob` → `AzureJob` lives in `Ph.Import.Ats/Icims/IcimsContentMapperService.cs`. Tests live in the dedicated `Ph.Ats.Icims.Tests` project (Easy Apply submission flows, mapper, service behaviour).

## API overview

The iCIMS REST API is a conventional resource-style HTTP API authenticated with an OAuth 2.0 client-credentials bearer token. Two endpoints drive job import:

1. **List** — `GET {Base_URL}/search/portals/{Portal}` returns a lightweight list of currently-published jobs (`id`, `portalUrl`, `self`, `updatedDate`).
2. **Detail** — `GET {Base_URL}/jobs/{id}?fields={JobDetailFields}` returns the full requisition. The list endpoint does not return job detail, so the import fans out one detail call per posting.

The import pipeline supports the shared summary-skip fast path for iCIMS. In steady state, `Ph.Import.Ats/Icims/IcimsVacancyService` uses the list response as `JobChangeSignal` input (`id` + parsed `updatedDate`) and only calls the detail endpoint for jobs whose timestamp is new, changed, or missing from the persisted index. Forced imports, full-refresh windows, disabled `Import:EnableFastImport`, or an empty summary timestamp fall back to the existing full detail fetch.

`{Base_URL}` defaults to `https://api.icims.com/customers/{CustomerId}` and can be overridden via `Icims:ApiBaseUriOverride`.

Addresses on `joblocation` / `additionallocations` are returned as references (`{ companyid, address (URL), id, value }`). The combined `value` string is unreliable to parse, so the service resolves each `(companyId, addressId)` pair via `GET {Base_URL}/companies/{companyId}/fields/addresses/{addressId}` and stamps the structured `IcimsAddress` onto every location that referenced the key. Lookups are cached per import run.

*Note:* A lot of iCIMS docs are behind a login so not accessible :cry:

References:
- https://developer.icims.com/
- https://developer.icims.com/REST-API/Getting-Started/Authentication-and-Authorization

## OAuth

| Setting | Default |
|---|---|
| Token endpoint | `https://login.icims.com/oauth/token` |
| Grant type | `client_credentials` |
| Audience | `https://api.icims.com/v1/` |
| Request body | **JSON** (`{ client_id, client_secret, audience, grant_type }`) — not form-urlencoded |
| Token TTL | 24h (`expires_in: 86400`) |
| Cache margin | TTL minus 2 minutes (clock-skew buffer) |
| Cache key | `HD:IcimsOAuthIntegrationToken:{CustomerId}:{ClientId}` |

The token cache lives in `IMemoryCache` and is guarded by a `SemaphoreSlim` against thundering-herd refreshes. `IcimsOAuthTokenService` is registered as a **singleton** so the cache survives across scopes.

## Config

```json
"PhCreative": {
  "Icims": {
    "CustomerId": "00000",
    "ApiBaseUriOverride": null,
    "OAuth": {
      "ClientId": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
      "ClientSecret": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
      "OAuthUrl": "https://login.icims.com/oauth/token",
      "Audience": "https://api.icims.com/v1/",
      "GrantType": "client_credentials"
    },
    "MaxConcurrentRequests": 5,
    "MaxJobsToFetch": null,
    "Portal": "Careers",
    "JobDetailFields": "field28220,folder,jobtitle,hiretype,...",
    "FieldMap": {
      "JobCategory": "field31015",
      "JobFamily": "field31016",
      "SubJobFamily": "field31017"
    }
  }
}
```

| Setting | Purpose |
|---|---|
| `CustomerId` | iCIMS tenant identifier. Used to derive `Base_URL` unless overridden. |
| `ApiBaseUriOverride` | Optional absolute URL; bypasses the `CustomerId`-derived base. Leave null in production. |
| `OAuth.ClientId` / `OAuth.ClientSecret` | OAuth client-credentials. Treat as secrets. |
| `OAuth.OAuthUrl` | Token endpoint. Defaults to the standard iCIMS login URL. |
| `OAuth.Audience` | OAuth audience claim. iCIMS requires this. |
| `OAuth.GrantType` | Always `client_credentials`. |
| `MaxConcurrentRequests` | Caps the fan-out when fetching targeted/full detail and resolving addresses. Default `5`. |
| `MaxJobsToFetch` | Local-dev cap on the number of jobs processed. Leave null/0 in production. |
| `Portal` | Portal slug for the list endpoint. Defaults to `Careers`. |
| `JobDetailFields` | Comma-separated `fields=` query parameter sent to the detail endpoint. Tenant-agnostic — the canonical list lives in `appsettings.json` and applies to every environment. Tenant-variant ids (job-family taxonomy) live in `FieldMap` instead. |
| `FieldMap` | Per-tenant iCIMS field ids for `JobCategory` / `JobFamily` / `SubJobFamily`. Defaults match the DiDi sandbox tenant; `appsettings.Production.json` overrides them. Auto-appended to the `fields=` query by `GetEffectiveJobDetailFields()`. See [Tenant-specific fields](#tenant-specific-fields) below. |

Secrets should come via `appsettings.Local.json` or `Ph.ConfigProviders` (encrypted DB settings), never committed.

## Sandbox vs production field IDs

DiDi's production tenant uses different field IDs for the job-family taxonomy:

| Concept | Sandbox | Production |
|---|---|---|
| Job category | `field31015` | `field31116` |
| Job family | `field31016` | `field31117` |
| Sub job family | `field31017` | `field31118` |

These three ids are configured via `IcimsConfig.FieldMap` (`PhCreative:Icims:FieldMap` in `appsettings.{Environment}.json`). Defaults match sandbox; `appsettings.Production.json` overrides them to the production ids. See [Tenant-specific fields](#tenant-specific-fields) below for the full flow.

## Field mapping (`IcimsContentMapperService`)

The mapper translates `IcimsJob` → `AzureJob`. List-node values are passed through `StripIcimsIdPrefix`, which removes the leading `"{numericId} - "` prefix iCIMS uses on most reference values (e.g. `"156779 - MX Credit & Credit Risk"` → `"MX Credit & Credit Risk"`).

| iCIMS field (JSON) | `IcimsJob` property | `AzureJob` field | Notes |
|---|---|---|---|
| `id` | `Id` / `Identifier` | (document key) | |
| `jobid` | `JobIdRef` | `Reference`, `AdditionalText` | Falls back to `Id` if blank |
| `jobtitle` | `JobTitle` / `Title` | `Title` | |
| `updateddate` | `UpdatedDate` | `DisplayDate`, `SourceUpdatedAt` | Parsed as `"yyyy-MM-dd hh:mm tt"` UTC; `DisplayDate` falls back to `DateTime.UtcNow`; `SourceUpdatedAt` powers summary-skip |
| `overview` | `OverviewHtml` | `Description`, `Summary` | HTML cleaned; summary is plain-text, ≤400 chars |
| `field28380` | `AboutCompanyHtml` | `AdditionalDescription1` | HTML cleaned |
| `responsibilities` | `ResponsibilitiesHtml` | `AdditionalDescription2` | HTML cleaned |
| `qualifications` | `QualificationsHtml` | `AdditionalDescription3` | HTML cleaned |
| `field28408` | `PerksHtml` | `AdditionalDescription4` | HTML cleaned |
| `field28433` | `EeoStatementHtml` | `AdditionalDescription5` | HTML cleaned |
| `field28220` | `EmployeeClass` | `EmploymentType` | Falls back to `positiontype` |
| `positiontype` | `PositionType` | `EmploymentType` (fallback) | |
| `hiretype` | `HireType` | `ContractType` | |
| `positionlevel` | `PositionLevel` | `ExperienceLevel` | |
| `field28113` | `LegalEntity` | `Company` | `.Value` only |
| `field28224` | `JobType` | `WorkPattern` | |
| `field28317` | `HierarchyT4` | `Division`, team `Name` (fallback) | Falls back to T2 |
| `field28124` | `HierarchyT2` | `Division` (fallback), team `Name` (fallback) | |
| `field29772` | `HierarchyT5` | team `SubTeam` (fallback) | |
| `field29773` | `HierarchyT6` | team `SubTeam` (fallback) | |
| `FieldMap.JobCategory` | `JobCategory` | team `Name` (preferred), `AdditionalText` | Sandbox `field31015`; production `field31116`. Resolved from `ExtraFields` post-fetch. |
| `FieldMap.JobFamily` | `JobFamily` | team `SubTeam` (preferred), `AdditionalText` | Sandbox `field31016`; production `field31117`. Resolved from `ExtraFields` post-fetch. |
| `FieldMap.SubJobFamily` | `SubJobFamily` | `AdditionalText` | Sandbox `field31017`; production `field31118`. Resolved from `ExtraFields` post-fetch. |
| `joblocation` | `JobLocation` | `Locations[0]` | Resolved address preferred over parsing `value` |
| `additionallocations` | `AdditionalLocations` | `Locations[1..]` | Resolved address preferred |
| `externalid` | `ExternalId` | `AdditionalText` | |
| `jobtype` | `FlsaStatus` | `AdditionalText` | |
| `field31030` | `RequisitionId` | `AdditionalText` | |
| `hiringmanager` | `HiringManager` | `AdditionalText` | `.Value` only |
| `recruiter` | `Recruiter` | `AdditionalText` | `.Value` only |
| `field29281` | `BackgroundCheckRequired` | `BackgroundCheckRequired` | Yes/No string |
| `field30761` | `ApdataPunchControl` | `ApdataPunchControl` | Brazil APDATA |
| `field30762` | `ApdataTimeSheetEligible` | `ApdataTimeSheetEligible` | Brazil APDATA |
| `field30765` | `ApdataWorkHours` | `ApdataWorkHours` | Brazil APDATA |
| `field30768` | `ApdataMonthlyWorkload` | `ApdataMonthlyWorkload` | Brazil APDATA |
| `portalUrl` (carried from list response) | `PortalUrl` | `ApplicationUrl` | The detail endpoint does not return this |

### Fetched but not mapped

These appear in `JobDetailFields` and are parsed into `IcimsJob`, but are not currently written to `AzureJob`:

- **Status / admin** — `folder`, `replacing`, `department` (confidential-hiring flag).
- **Hierarchy T0, T1, T3** — `field28122`, `field28123`, `field28125`.
- **Stakeholders** — `field28564` (secondary HM), `secondaryrecruiter`, `field28314` (local HRBP), `field30453` (head HRBP), `field28396` (TA coordinator), `field28516` (sourcer).
- **Misc sandbox catch-alls** — `field28311`, `field28143`, `field28308`, `field31031` (link to update).
- **Links** — HATEOAS `self` link.

When mapping a new field, prefer adding a structured property on `AzureJob` (filterable / facetable) over stuffing it into `AdditionalText`. If a field is genuinely unused, trim it from `PhCreative:Icims:JobDetailFields` in `appsettings.json` to shrink the payload.

### Tenant-specific fields

Split of responsibilities:

- **`JobDetailFields`** (string in `appsettings.json`) — every non-tenant-specific field id. Identical across sandbox and production, so a single canonical list works everywhere.
- **`FieldMap`** — the tenant-variant ids (`JobCategory`, `JobFamily`, `SubJobFamily`). Defaults in `IcimsFieldMap` match the DiDi sandbox; `appsettings.Production.json` overrides them with the production ids.

At request time, `IcimsConfig.GetEffectiveJobDetailFields()` concatenates the two (deduplicated, case-insensitive). So the `fields=` query parameter becomes:

- Dev / sandbox: `...,jobtype,field31015,field31016,field31017`
- Production: `...,jobtype,field31116,field31117,field31118`

The DTO side is symmetric: `IcimsJob.JobCategory` / `JobFamily` / `SubJobFamily` are **not** bound by `[JsonPropertyName]`. Whatever id the tenant returns lands in `IcimsJob.ExtraFields` (a `[JsonExtensionData]` catch-all), and `IcimsJobBoardService.ResolveTenantFieldMap` copies the configured field's value onto the strongly-typed property before the content mapper runs.

You only ever need to touch `JobDetailFields` if you want to add or remove a non-tenant-specific field — and that change applies to every environment.

If a future tenant has yet another field whose id differs between sandbox and production, follow the same pattern:

1. Add it as a property on `IcimsFieldMap` (sandbox id as default).
2. Override it in `appsettings.Production.json`.
3. Read it in `IcimsJobBoardService.ResolveTenantFieldMap` via `ReadStringField(extras, fieldMap.YourNewField)`.
4. **Don't** add it to `JobDetailFields` — `GetEffectiveJobDetailFields()` already appends everything `IcimsFieldMap.GetAllFieldIds()` yields.

**Don't** re-add `[JsonPropertyName("field310##")]` to the affected properties — it would re-hardcode the sandbox shape and silently break production.

## Integration checks

`IcimsIntegrationChecksService` implements `IIntegrationInfoService` and is surfaced in the Happydance back-office dashboard. It runs:

- **Config checks** — `CustomerId`, derived API base URI, OAuth URL, ClientId/Secret (redacted), Audience, Portal, and Forms-enabled/provider alignment.
- **Live checks** (only when the minimum OAuth config is present) — a real OAuth token request, and a `GET /search/portals/{Portal}` ping.

`SupportsIntegrationJson` is `false` — iCIMS does not expose a single "integration JSON" document.

## Triggering an import

Imports run via `Ph.Import.Ats`'s `JobImportController.RunImport()`. Set `Import:AtsProvider = "Icims"` and `Import:IndexProvider = "AzureSearch"` in `appsettings.json`, then hit `/Umbraco/Surface/JobImport/RunImport?key={RunKey}`. The upstream pipeline now uses the iCIMS list response for summary-skip when allowed (`list → changed-id detail fan-out → address resolution → mapping → Azure AI Search update`) and falls back to full fan-out when the fast path is bypassed. This project provides only the iCIMS-facing services.

## Example JSON shapes

### OAuth token response
```json
{
    "access_token": "ey....",
    "scope": "data-transfer-assembler:stream:....",
    "expires_in": 86400,
    "token_type": "Bearer"
}
```

### Jobs List `/search/portals/Careers`
```json
{
    "searchResults": [
        {
            "portalUrl": "https://null/jobs/10349/investigate-supervisor/job",
            "self": "https://api.icims.com/customers/13274/portals/17/10349",
            "id": 10349,
            "updatedDate": "2025-04-30 08:05 AM"
        },
        {
            "portalUrl": "https://null/jobs/10348/accounting-manager/job",
            "self": "https://api.icims.com/customers/13274/portals/17/10348",
            "id": 10348,
            "updatedDate": "2025-04-30 08:05 AM"
        }
    ]
}
```

### /jobs/`:id`

```json
{
    "secondaryrecruiter": {
        "profile": "https://api.icims.com/customers/13274/people/6582",
        "id": 6582,
        "value": "Amanda Gebran"
    },
    "hiringmanager": {
        "profile": "https://api.icims.com/customers/13274/people/7779",
        "id": 7779,
        "value": "Ramsés Ramírez Sanson"
    },
    "positionlevel": {
        "id": "C3874",
        "formattedvalue": "D7",
        "value": "D7"
    },
    "field29281": "No",
    "externalid": "10020097",
    "field30453": {
        "profile": "https://api.icims.com/customers/13274/people/6999",
        "id": 6999,
        "value": "Nan Yu"
    },
    "qualifications": "<p>HTML</p>",
    "jobid": "2023-10348",
    "field28317": {
        "profile": "https://api.icims.com/customers/13274/companies/5027",
        "id": 5027,
        "value": "157383 - SSL Mobility&Food"
    },
    "responsibilities": "<p>HTML</p>",
    "field28311": "_",
    "field28113": {
        "profile": "https://api.icims.com/customers/13274/companies/168",
        "id": 168,
        "value": "174 - ASESORÍAS DF S.A.S"
    },
    "hiretype": {
        "id": "D15002",
        "formattedvalue": "Replacement",
        "value": "Replacement"
    },
    "links": [
        {
            "rel": "self",
            "title": "The current profile being viewed.",
            "url": "https://api.icims.com/customers/13274/jobs/10348"
        }
    ],
    "field28396": {
        "profile": "https://api.icims.com/customers/13274/people/6564",
        "id": 6564,
        "value": "Liliana Nava Salas"
    },
    "department": {
        "id": "D37002041002",
        "formattedvalue": "No",
        "value": "No"
    },
    "field28314": {
        "profile": "https://api.icims.com/customers/13274/people/7165",
        "id": 7165,
        "value": "Sufang Guo"
    },
    "field28380": "<p>HTML</p>",
    "overview": "<p>HTML</p>",
    "jobtitle": "Accounting Manager",
    "recruiter": {
        "profile": "https://api.icims.com/customers/13274/people/807268",
        "id": 807268,
        "value": "Franco García"
    },
    "field31015": "15 - ProfessionalServices",
    "replacing": "-",
    "field31016": "127 - Finance",
    "field28308": {
        "id": "28189",
        "value": "127 - Finance"
    },
    "folder": {
        "id": "D31001",
        "formattedvalue": "Approved",
        "value": "Approved"
    },
    "positiontype": {
        "id": "D12003",
        "formattedvalue": "Specialist",
        "value": "Specialist"
    },
    "field28408": "<p>HTML</p>",
    "field28124": {
        "profile": "https://api.icims.com/customers/13274/companies/439",
        "id": 439,
        "value": "100507 - 财务会计中心"
    },
    "field28123": {
        "profile": "https://api.icims.com/customers/13274/companies/291",
        "id": 291,
        "value": "100445 - Finance & Operation Management Department"
    },
    "updateddate": "2025-04-30 08:05 AM",
    "field28122": {
        "profile": "https://api.icims.com/customers/13274/companies/269",
        "id": 269,
        "value": "106637 - S&FO"
    },
    "field28220": {
        "id": "C28338",
        "formattedvalue": "Temporary",
        "value": "Temporary"
    },
    "field28143": {
        "id": "28149",
        "value": "15 - Professional Services"
    },
    "joblocation": {
        "companyid": 90,
        "address": "https://api.icims.com/customers/13274/companies/90/fields/addresses/61",
        "id": 61,
        "value": "20015 - Bogota - Av. Cra 19 17th floor Bogota,  100-45 Colombia "
    },
    "field28125": {
        "profile": "https://api.icims.com/customers/13274/companies/2959",
        "id": 2959,
        "value": "156388 - IBG Mobility&Food Accounting"
    },
    "field28224": {
        "id": "C30692",
        "formattedvalue": "Test",
        "value": "Test"
    }
}
```

### /companies/`:CompanyID`/fields/addresses/`:ID`

Addresses are returned as references on the job detail, so the service resolves them into structured `IcimsAddress` objects via this endpoint. The `value` field on the reference is unreliable to parse, so the service ignores it and uses only the structured response from this endpoint.

```json
{
    "addresscity": "Mexico City",
    "addresszip": "06500",
    "addressstate": {
        "id": "D41143016",
        "abbrev": "MEX",
        "value": "México"
    },
    "addresscountry": {
        "id": "D41143",
        "abbrev": "MX",
        "value": "Mexico"
    },
    "addressstreet1": "Colonia Cuauhtémoc,"
}
```

## Easy Apply

The iCIMS Easy Apply path implements the generic provider contract:

- `EasyApply/IcimsApplicationProviderAdapter` — `IApplicationProviderAdapter` for `ApplicationFormProvider.Icims`. Orchestrates the four-step transaction (`GET /people/by-email` → `POST /people` → `PATCH /people/{id}/fields/resume/binary` → `POST /applicantworkflows`). Handles the duplicate-email failover and "already applied" graceful response from DiDi.md §9.1–§9.2.
- `EasyApply/IcimsApplicationFormBuilder` — assembles the `ApplicationFormResponse` from the configured `ExtraFields` block. Sections render in canonical order (`cv` → `candidate` → `workflow` → `dataProtection`).
- `EasyApply/IcimsApplicationSubmissionMapper` — translates `ApplicationSubmitRequest` into `IcimsApplicationSubmission` (person + resume + workflow). Applies `Wrap` rules per field: `raw` strings, `listNode` (`{ "id": "C####" }`), `boolean`, `number`, `constant`, `phone` (mobile-default array entry), `link`.
- `Services/IcimsApplicationService` — REST surface for the four iCIMS endpoints. The resume PATCH is sent as `multipart/form-data` with a single `form-data; name="file"; filename="..."` part (inner `Content-Type: application/octet-stream`); DiDi's tenants 415 a bare `application/octet-stream` body, despite what the original spec lists.
- `Config/IcimsEasyApplyConfig` — bound from `PhCreative:Icims:EasyApply`. `CandidateFolderId` (default `D32007` / `Cand:Active`), `WorkflowStatusId` (default `C2010`), the three source-tracking strings, `ResumeMaxBytes`, and the `ExtraFields` block.

### Field map

The field set is **configuration-driven**, not code-driven. `appsettings.json` ships a default `PhCreative:Icims:EasyApply:ExtraFields:Sections` array that mirrors DiDi.md §3.2 (identity + workforce-auth + former-employment + links + demographics + retention consent + US/Brazil conditionals). Per-environment overrides go in `appsettings.Local.json` or `Ph.ConfigProviders`.

The config is a list of **Sections**, each owning its own `Fields[]`. Section ids match the rendered form section ids and are the lookup keys used by `UmbracoApplicationFormContentProvider` to resolve heading/copy from `IcimsApplicationPage`.

Each section declares:
- `Section` — the FE-facing section id (e.g. `candidate`, `screening`, `voluntaryDisclosures`, `dataProtection`, or custom ids like `usVisa` / `brazilIntern`).
- `Order` — optional sort order. Built-in section ids have canonical defaults; conditional sections typically opt in (40, 50).
- `Match[]` — optional predicates evaluated against the resolved job's `JobAttributes`. An empty / absent `Match` means the section is always active. With predicates, every one must evaluate true for the section to surface.
- `Fields[]` — the field definitions for that section.

Each field defines:
- `FieldId` — stable form id (e.g. `firstName`, `workAuth`, `usSponsorship`).
- `IcimsField` — the iCIMS API property name (e.g. `firstname`, `field29518`).
- `Stage` — `person` (lands on `/people`), `workflow` (lands on `/applicantworkflows`), or `both`.
- `Wrap` — how the submitted value is serialised: `raw` / `listNode` / `boolean` / `number` / `constant` / `phone` / `link`.
- `Options[]` — inline listnode option ids for short fixed enums (most demographic fields).
- `VisibleWhen` — conditional client-side visibility on another field's value.

### Conditional sections

US sponsorship and Brazil intern fields live inside their own sections, each with a `Match[]` clause:

| Section | Predicates | Fields enabled |
|---|---|---|
| `usVisa` | `primaryCountryCode = US` | `usSponsorship`, `usOpt`, `usOptDetails` |
| `brazilIntern` | `primaryCountryCode = BR` AND `employeeClassId in [C28336, C28338]` | `brStudySchedule`, `brGraduationDate`, `brEnglishLevel`, `brSelfDeclaration` |

Sections without a `Match` clause are always active. The submission mapper re-evaluates the same conditions on the way back in so a tampered FE can't smuggle US fields into a non-US job.

### Demographic fields are flat strings, not listnodes

DiDi's iCIMS person schema (verified via `GET /profiledefinitions/v1/person/schema`) types every demographic / Yes-No / consent field as `"type": "string"` — **not** a relational `ListNode`. Submission sends the candidate's selection as the plain label text (`"Female"`, `"Prefer not to say"`, `"Yes"`, etc.), so no `C####` option-id lookup is required. If a future tenant exposes any of these as true listnodes, switch the relevant field's `Wrap` from `raw` to `listNode` and populate `Options[].Value` with the `C####` id while keeping the label in `Options[].Label`.

### Source tracking

Every workflow submission carries the static values from `IcimsEasyApplyConfig`:

- `sourcechannel`: `Applied`
- `source`: `DiDi Career Website`
- `sourcename`: `DiDi Career Website`

## Apply Payloads

### /people/812802

Example fetching a candidate by ID:

```json
{
    "firstname": "John",
    "folder": {
        "id": "D32001",
        "formattedvalue": "Contact",
        "value": "Contact"
    },
    "links": [
        {
            "rel": "self",
            "title": "The current profile being viewed.",
            "url": "https://api.icims.com/customers/13274/people/812802"
        }
    ],
    "email": "johndoe@example.com",
    "lastname": "Doe"
}
```

via email search:

### /people/by-email?email=johndoe@example.com&fields=id,firstname,lastname,email,folder

```json
{
    "firstname": "John",
    "folder": {
        "id": "D32001",
        "formattedvalue": "Contact",
        "value": "Contact"
    },
    "links": [
        {
            "rel": "self",
            "title": "The current profile being viewed.",
            "url": "https://api.icims.com/customers/13274/people/812802"
        }
    ],
    "id": 812802,
    "email": "johndoe@example.com",
    "lastname": "Doe"
}
```

### Create Candidate basic

`/people` POST body to create a candidate with basic info and place in "Active" folder:

```json
{
  "folder": {
    "id": "D32007",
    "value": "Cand:Active"
  },
  "firstname": "John",
  "lastname": "Doe",
  "email": "johndoe@example.com",
  "externalid": "SF_CANDIDATE_ID_12345",
  "roles": {
    "candidate": true,
    "employee": false,
    "hiringmanager": false
  }
}
```

### Create Application

`/applicantworkflows` POST body to create an application for a candidate on a job:

```json
{
  "baseprofile": 9297, // job ID
  "associatedprofile": 812802, // candidate ID
  "source": "Happydance",
  "status": {
    "id": "D10100",
    "value": "Recently Applied"
  }
}
```
