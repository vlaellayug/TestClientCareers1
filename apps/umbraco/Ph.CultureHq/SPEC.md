# Culture HQ — Stories block for Umbraco 13 Happydance CMS

https://happydance.atlassian.net/browse/HDPRODUCT-6

## Problem
Culture HQ customers want their approved CultureHQ stories surfaced on their careers site without bespoke per-client layout work. The existing "CultureHq Stories" CMS block is a placeholder (title only). This epic turns it into a working block: content editors select from the customer's approved/published stories (served by the CultureHQ Trusted Partner Approved Stories API), the selected stories are snapshotted into the CMS, and the block is exposed through the Content Delivery API for the front end to render.

### Success criteria
- [ ] Editors can search and select approved/published CultureHQ stories from within the CultureHq Stories block.

- [ ] Selected stories are persisted (snapshot) and returned via the Content Delivery API in the agreed CultureHQStoriesBlock contract.

- [ ] The partner API token is held server-side (AppSettings) and never reaches the browser.

- [ ] The block mirrors the other block's authoring properties for type like subheadings and headings, plus a "Show as a carousel" toggle.

- [ ] End-to-end validated on the demo site against CultureHQ staging (org Happydance).

### Decisions
- Decision (2026-06-15): Storage model is snapshot-at-selection — the picker stores each selected story's id plus a snapshot of its JSON, and the Delivery API serves from the stored snapshot. Rationale: decouples delivery from CultureHQ availability/rate limits and respects the feed's Cache-Control: no-store (we persist an editorial selection, not a cache). v1 refresh is manual (re-pick); automated refresh deferred.

- Decision (2026-06-15): Organisation is configured per site in AppSettings (one careers site = one CultureHQ organisation), not per block. Demo/staging org: Happydance.

- Decision (2026-06-15): Epic scope stops at "selected, persisted, and exposed via the Content Delivery API". Front-end rendering on the careers site (Brand Configurator styling, carousel UI) is separate Base front-end work and is out of scope here.

### Notes
umbraco-bound: the picker is an AngularJS property editor and the proxy/value converters are v13-specific surfaces — all rework on the v14 migration.

Open risk: CultureHQ media URLs may be time-limited signed URLs; snapshotting them means stored URLs can expire. Confirm TTL with CultureHQ; may need media re-resolution at delivery/render in a fast-follow

**OpenAI YML**: CultureHQ Trusted Partner Approved Stories API: [Openapi](openapi.yml)

## Add CultureHQ partner API configuration to AppSettings

### Context
The CultureHQ Approved Stories API is a server-to-server, token-authenticated feed (Bearer token, partner-scoped). The token must never reach client-side code. organization is a required per-request parameter matched against the partner allowlist — one careers site maps to one CultureHQ organisation, so it is configured per site alongside the token.

Spec: CultureHQ Trusted Partner Approved Stories API (OpenAPI.

### Configuration
Add a CultureHQ AppSettings section bound via IOptions:

- BaseUrl — staging https://staging-v2.culturehq.com, production https://app.culturehq.com

- ApiToken — trusted-partner Bearer token (secret)

- Organization — per-site organisation name (demo/staging: Happy Dance)

- Register an API client (using `Ph.Rest`) with the base URL and a default `Authorization: Bearer` header sourced from options.

- Staging values (low-value, to be rotated):

- Base URL: https://staging-v2.culturehq.com

- Organization: Happydance

- Token: from appSettings (DB)

### Acceptance criteria
- A CultureHQ options class exists with BaseUrl, ApiToken, Organization, bound from AppSettings and validated on startup (fail fast if ApiToken or Organization is missing).

- Token is read server-side only; it is not emitted to any client-rendered output or back-office payload.

- Staging values configured on the demo site (new-demo.happydance.website).

- A rest client is registered against the configured base URL.

### Out of scope
- Production token provisioning (handled out of band with CultureHQ).

- Per-block organisation selection — organisation is per site for v1.

## Build CultureHQ Approved Stories API client service

### Description
As a developer surfacing CultureHQ stories in the CMS,
I want a typed server-side client for the Approved Stories API,
so that the back office can search and fetch approved/published stories reliably with proper auth, paging, and error handling.

### Context
`GET /api/partner/approved-stories` returns APPROVED and PUBLISHED stories for the configured organisation, scoped to the partner token. Server-to-server only. Responses carry C`ache-Control: no-store`, and media URLs may be time-limited signed URLs.

Uses the `AppSettings` options. Spec: [Openapi](openapi.yml)

### Behaviour
`GET /api/partner/approved-stories` with Bearer auth from the CultureHQ options.

Parameters: organization (from options), optional query, limit (default 20, max 50), cursor. includeTranscriptWords left false for v1.

- Map the full response to DTOs: stories[] (id, title, status, createdAt, updatedAt, author, campaign, prompt, body, transcript, tags, bodyTags, media, match), pagination (limit, nextCursor, hasMore), search (query, mode).

- Cursor pagination: pass pagination.nextCursor as cursor; stop when hasMore is false. Do not reuse a cursor across a changed organisation/query/limit.

### Acceptance criteria
- Client returns a typed result for a valid request against staging (org Happy Dance).

- limit is clamped to 1–50.

- Error handling maps API error codes to typed outcomes: 400 (invalid_query, invalid_organization), 401 (missing_token, invalid_token, inactive_token, inactive_partner), 429 (rate_limited, surfacing X-RateLimit-Reset when present), 500 (partner_approved_stories_failed).

- 429 and 5xx are backed off / surfaced to the caller rather than swallowed.

- No response caching is introduced (honour no-store).

### Out of scope
- Persisting stories.

- includeTranscriptWords / word-level transcript timing.

## Add back-office proxy endpoint for CultureHQ story search

### Description
As a content editor using the CultureHq Stories block,
I want the back office to search and list CultureHQ stories,
so that I can find and select stories without the API token ever reaching the browser.

### Context
The property editor (AngularJS in v13) runs client-side and must not hold the partner token. It calls a server-side Umbraco back-office endpoint, which uses the CultureHQ client to talk to the API. Organisation comes from the per-site options.

### Behaviour
- Authorised Umbraco back-office API controller (back-office auth required), reachable only by authenticated CMS users.

- Accepts query (optional), limit, cursor; calls the CultureHQ client with the per-site organization.

- Returns the story list plus pagination for the picker to render and page through.

### Acceptance criteria
- Endpoint requires back-office authentication; anonymous requests are rejected.

- Token is never present in the response or any client-visible payload.

- query is passed through; an empty/no-query request returns the latest approved stories.

- Pagination (cursor / hasMore) is exposed to the editor.

- API error states (rate limit, invalid organisation, server error) return a structured response the editor can render as a message.

### Notes
v13 back-office API controller — AngularJS-era surface; rework on the v17 migration.

## Build CultureHq Stories block: Element Type + story picker property editor

### Description
As a content editor,
I want the CultureHq Stories block to mirror the FAQs block, with a story picker in place of FAQs and a 'Show as a carousel' toggle,
so that I can compose a stories section with the same authoring controls as other content blocks.

### Context
The existing "CultureHq Stories" block is a placeholder (title only). This replaces it with a full Element Type whose properties mirror the FAQs block, swapping the FAQs property for a CultureHQ story picker, plus one new showAsCarousel toggle. Copy the standard property editors/configs directly from faqsBlock so behaviour and validation match.

Element Type properties (mirror faqsBlock + additions)
Property

Type

Notes

stories

CultureHQ story picker (this ticket)

Replaces the FAQs property

showAsCarousel

Toggle (bool)

New

eyebrowText

Text

Mirror faqsBlock

introText

Rich text

Mirror faqsBlock

contentAlignment

As faqsBlock

Mirror faqsBlock

heading

Text (HTML-encoded), required

Mirror faqsBlock

hideHeading

Toggle (bool)

Mirror faqsBlock

anchorId

Text

Mirror faqsBlock

darkMode

Toggle (bool)

Mirror faqsBlock

### Story picker behaviour
- AngularJS property editor (package.manifest + view + controller).

- Calls the back-office proxy to search (query) and page through approved stories.

- Editor can search, multi-select, reorder, and remove stories.

- On selection, stores story id + snapshot JSON per the agreed storage model

### Acceptance criteria
- CultureHq Stories Element Type exposes all properties above; the standard ones behave identically to faqsBlock.

- showAsCarousel defaults to off.

- Picker lists approved stories and supports search, paging, multi-select, reorder, and remove.

- Selecting a story persists its id and snapshot (no token client-side).

- Empty / error / rate-limit states render a clear message in the editor.

### Notes
v13 AngularJS property editor — rework on the v17 migration.

## Persist selected stories and expose CultureHq Stories block via Content Delivery API

### Description
As a consumer of the Content Delivery API,
I want the CultureHq Stories block to return the selected stories and block settings in a stable shape,
so that the front end can render the section from stored data without calling CultureHQ.

### Context
Per the agreed storage model, the picker (HDPRODUCT-95) stores each selected story's id + snapshot JSON at selection time. The Delivery API serves from that stored snapshot — decoupled from CultureHQ availability/rate limits and consistent with the feed's no-store policy (we persist an editorial selection, not a cache of the feed).

### Behaviour
`IPropertyValueConverter` for the published model of the stories property.

A converter so the block is exposed through the custom `Ph.ContentApi` content delivery API.

Delivery output for the block matches this contract:

```json
CultureHQStoriesBlock = {
  stories: Array<Story>;
  showAsCarousel: boolean;
  eyebrowText?: string;
  introText?: RichTextValue;
  contentAlignment?: string;
  heading: string;            // HTML-encoded
  hideHeading?: boolean;
  anchorId?: string;
  darkMode?: boolean;
}
```
Story carries the snapshot fields stored at selection (id, title, status, author, campaign, prompt, body, transcript, tags, bodyTags, media), excluding transcriptWords.

### Acceptance criteria
- A page with a populated CultureHq Stories block returns the contract above via the Delivery API.

- stories preserves editor order.

- showAsCarousel and all settings fields serialise correctly.

- No CultureHQ API call occurs at delivery time.

### Decision / risk — signed media URLs
CultureHQ media URLs may be time-limited signed URLs, so snapshotting them means stored URLs can expire. v1 mitigation: manual refresh by re-opening/re-picking the block. Confirm signed-URL TTL with CultureHQ — if TTLs are short, we may need to re-resolve media at delivery or render time as a fast-follow. Tracked as a v1 limitation, not a blocker.

### Out of scope
Automated/scheduled snapshot refresh.

Front-end rendering on the careers site (separate Base front-end work).

## Current Status

There is a new `Ph.CultureHq` project in the solution that references `Ph.Rest`.

There is a new section in `appsettings.json` for CultureHQ configuration:

```json
    "CultureHq": {
      "BaseUrl": "https://staging-v2.culturehq.com",
      "Organization": "Happy Dance",
      "Token": "<db>"
    }
```

First steps are to create the REST client and associated services and bind the `IOptions<CultureHqOptions>`. Then we can build the back-office proxy and property editor to search and select stories, and finally implement the snapshot storage and Delivery API exposure.