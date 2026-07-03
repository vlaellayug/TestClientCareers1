# Ph.CultureHq

Integrates the **CultureHQ Trusted Partner Approved Stories API** into the Happydance
back office, so editors can curate a selection of approved/published CultureHQ stories on a
page and have them served through the Content API — without any per-client bespoke work and
without the partner token ever reaching the browser.

## Overview

The flow is:

* An editor adds a **CultureHq Stories** block to a page and opens the **story picker**.
* The picker (AngularJS property editor) calls a **back-office proxy** in this project, which
  uses a server-side **typed client** to call CultureHQ's `GET /api/partner/approved-stories`
  with the partner Bearer token and the per-site organisation.
* The editor searches, multi-selects, reorders, and removes stories. Each selection is stored
  as `{ id, snapshot }` — the story id plus a **full JSON snapshot** of the story taken at
  selection time (the *snapshot-at-selection* model).
* On the published page, the Content API serialises the block from the **stored snapshot**.
  **No CultureHQ call is made at delivery time** — this decouples delivery from CultureHQ
  availability/rate limits and respects the feed's `Cache-Control: no-store` (we persist an
  editorial selection, not a cache of the feed).

### Why snapshot, not live-fetch
The feed is token-authenticated and explicitly non-cacheable, and media URLs may be
time-limited signed URLs. Persisting the editor's selection keeps the published site fast and
resilient. The v1 refresh story is **manual re-pick**; automated refresh is out of scope.

> **Known limitation:** snapshotted media URLs may be signed and can expire. If CultureHQ's
> signed-URL TTL turns out to be short, a fast-follow may re-resolve media at delivery/render
> time. Tracked as a v1 limitation, not a blocker.

## Where the pieces live

This is a cross-cutting feature; only the server-side integration lives in this project.

| Concern | Location |
|---|---|
| Config / `IOptions`, REST client, token service, wire DTOs, typed client, composer | **`Ph.CultureHq`** (this project) |
| Back-office proxy controller | **`Ph.CultureHq/BackOffice`** |
| Shared snapshot contract (`Story`, `Campaign`, `BodyTag`, `Media`, `MediaImage`) | **`Ph.ContentApi.Contracts/Models/CultureHq`** |
| Published block model `CultureHqStoriesBlock` | **`Ph.Modules/Blocks`** |
| AngularJS story picker (manifest, view, controller, resource) | **`Ph.App_Plugins/wwwroot/Ph.CultureHqStoryPicker`** |
| `blockCultureHqStories` Element Type + the picker Data Type + block-list wiring | **Umbraco back office / uSync content** (not code) |

The snapshot contract lives in `Ph.ContentApi.Contracts` (not here) because `Ph.Modules` must
not reference feature-implementation projects, but it already references the contracts project.
One canonical shape is therefore shared by the client mapping, the proxy response, the stored
JSON, and the Content API output.

### How it reaches the Content API
This codebase does **not** use stock Umbraco Delivery API converters for blocks; the custom
`Ph.ContentApi` pipeline (`ProjectTypeProcessor`) serialises any `Ph.*` typed model's public
properties into camelCase JSON. So the delivery contract is driven entirely by the public
properties of `CultureHqStoriesBlock` and the `Story` POCO it exposes — there is **no**
`IDeliveryApiPropertyValueConverter` for the `stories` property. `CultureHqStoriesBlock`
deserialises the stored snapshot JSON directly in its constructor.

## Configuration

Configured under `PhCreative:CultureHq` in `appsettings.json` (secrets are DB-backed):

```json
"PhCreative": {
  "CultureHq": {
    "BaseUrl": "https://staging-v2.culturehq.com",
    "Organization": "Happy Dance",
    "Token": "<db>"
  }
}
```

| Setting | Purpose |
|---|---|
| `BaseUrl` | CultureHQ API base. Staging `https://staging-v2.culturehq.com`; production `https://app.culturehq.com`. |
| `Organization` | The per-site CultureHQ organisation name. Sent as the `organization` parameter. Demo/staging: `Happy Dance`. |
| `Token` | The trusted-partner Bearer token (secret). Server-side only. |

All three are **required** and validated at startup (`ValidateDataAnnotations` +
`ValidateOnStart`) — a missing token or organisation fails the app fast at boot. To swap a
token, change the config value; no code change is needed.

## Back-office endpoint

```
GET /umbraco/backoffice/Ph/CultureHqStories/Search?query={optional}&limit={1-50}&cursor={optional}
```

Requires back-office authentication (`UmbracoAuthorizedApiController`). `limit` defaults to 20
and is clamped to 1–50. An empty `query` returns the latest approved stories. Paging is
cursor-based — pass the previous response's `pagination.nextCursor` and stop when `hasMore`
is false.

### Response contract — always HTTP 200

The endpoint **always** responds with HTTP 200 and an `ok` envelope. This is deliberate:
Umbraco's back-office HTTP interceptor treats a 401/403 from a `/umbraco/backoffice/` URL as an
expired CMS session and redirects to the login screen. A *downstream* CultureHQ failure (e.g. a
bad partner token returning 401) must not look like that, so it is returned as a structured
body and logged server-side instead.

Success:

```json
{ "ok": true, "stories": [ /* Story[] */ ], "pagination": { "limit": 20, "nextCursor": null, "hasMore": false } }
```

Failure (the picker shows `message` inline):

```json
{ "ok": false, "code": "unauthorized", "message": "CultureHQ rejected the connection. The API token may be missing or invalid — please contact an administrator." }
```

`code` is one of `invalid_organization`, `invalid_query`, `unauthorized`, `rate_limited`,
`server_error`, `transport_error`. The technical detail (outcome, HTTP status, upstream error
code) is logged via Serilog at Warning in both the client and the controller; it is never
included in the editor-facing message.

## Block contract (Content API)

A populated CultureHq Stories block serialises as:

```ts
CultureHQStoriesBlock = {
  stories: Story[];          // editor order preserved
  showAsCarousel: boolean;   // defaults off
  eyebrowText?: string;
  introText?: RichTextValue;
  contentAlignment?: string;
  heading: string;           // HTML-encoded
  hideHeading?: boolean;
  anchorId?: string;
  darkMode?: boolean;
}
```

`Story` carries the snapshot fields (`id`, `title`, `status`, `author`, `campaign`, `prompt`,
`body`, `transcript`, `tags`, `bodyTags`, `media`) — excluding word-level transcript timing
(`transcriptWords`) and the search `match` envelope. All settings fields except `stories` and
`showAsCarousel` mirror the FAQs block.

## Setting up the block in Umbraco

The C# and picker assets are in source; the content structure is created in the back office:

1. Create a **Data Type** whose property editor is **CultureHQ Story Picker**
   (`Ph.CultureHqStoryPicker`).
2. Create the **`blockCultureHqStories`** Element Type, mirroring the FAQs block's property
   aliases — `heading` (required, HTML-encoded), `hideHeading`, `eyebrowText`, `introText`,
   `contentAlignment`, `anchorID`, `darkMode` — plus `stories` (the new Data Type) and
   `showAsCarousel` (true/false toggle, default off).
3. Wire it into the page block-list config in place of the old placeholder block.

## Verifying end-to-end

1. Authenticated in the back office, hit
   `/umbraco/backoffice/Ph/CultureHqStories/Search?limit=5` against the configured staging org
   — confirm a story list + pagination return and **no token** appears in the response.
2. Open a page with the block; search, multi-select, reorder, remove; save; reopen and confirm
   the selection and order persist; confirm `showAsCarousel` defaults off.
3. Request the page through the Content API; assert the `CultureHQStoriesBlock` contract above,
   `stories[]` in editor order, and that **no outbound CultureHQ call** happens at delivery.
4. To check fail-fast, remove `Token` locally and confirm the app refuses to start; restore it.

## Notes for the v14/v17 migration

The AngularJS property editor, the v13 back-office API controller, and the property value
converters are all v13-specific surfaces and will need rework on the back-office migration.
