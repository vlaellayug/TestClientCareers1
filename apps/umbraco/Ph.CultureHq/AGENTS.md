# AGENTS.md - Ph.CultureHq

## Purpose
`Ph.CultureHq` integrates the **CultureHQ Trusted Partner Approved Stories API** so editors
can select approved/published stories in the back office. It owns the server-side API client
(config, token, REST client, DTOs, typed outcomes) and the back-office proxy the AngularJS
story picker calls. See [README.md](README.md) for the full feature and the parts that live
in other projects.

## Core Model
- Server-to-server only. A static partner **Bearer token** (`PhCreative:CultureHq:Token`)
  authenticates to CultureHQ and **must never reach the browser**.
- One careers site = one CultureHQ **organisation** (`PhCreative:CultureHq:Organization`),
  read from config inside the client — never accepted from the caller/request.
- Storage is **snapshot-at-selection**: the picker stores each selected story's id + a JSON
  snapshot; the Content API serves from that snapshot. **No CultureHQ call at delivery time.**

## Boundaries
- This project owns: `CultureHqConfig`, the REST client + token service (`HttpRest/`), the
  wire DTOs + error model (`Models/`), the typed client service (`Services/`), the composer,
  and the back-office proxy controller (`BackOffice/`).
- The shared **snapshot contract** (`Story`, `Campaign`, `BodyTag`, `Media`, `MediaImage`)
  lives in `Ph.ContentApi.Contracts/Models/CultureHq` — not here — so `Ph.Modules` can consume
  it without referencing this feature project. Map the wire DTOs onto those contracts.
- The published block model (`CultureHqStoriesBlock`) lives in `Ph.Modules/Blocks`; the
  picker assets live in `Ph.App_Plugins/wwwroot/Ph.CultureHqStoryPicker`. Do not move those here.
- Project references are limited to `Ph.Rest` and `Ph.ContentApi.Contracts` (+ `Umbraco.Cms`).

## Rules
- **Never return HTTP 401/403 from the back-office controller.** Umbraco's back-office HTTP
  interceptor treats those as an expired CMS session and forces the login screen. The request
  is already authenticated by `UmbracoAuthorizedApiController`; any failure (including a
  CultureHQ 401 from a bad token) is a *downstream* error and is returned as **HTTP 200 with a
  `{ ok:false, code, message }` envelope** and logged server-side. Success is
  `{ ok:true, stories, pagination }`.
- Keep editor-facing messages friendly and **free of token/config detail**; the technical
  detail (outcome, status, error code) goes to the Serilog log only.
- The token is built once from options in `CultureHqTokenService` (registered Singleton).
  Don't add an OAuth round-trip — it's a static bearer token.
- Honour the feed's `Cache-Control: no-store` — **do not add response caching**.
- Clamp `limit` to 1–50 (default 20). Pass `organization` from options, and
  `includeTranscriptWords=false` (v1). Page with the cursor; stop when `hasMore` is false.
- Map HTTP status/error code to `CultureHqOutcome` in one place (`CultureHqStoriesClient`).
  429 is logged and surfaced as `RateLimited` (the shared `ResponseWrapper` does not expose
  `X-RateLimit-Reset`; surfacing the reset time is a deferred fast-follow).
- Startup is fail-fast: `CultureHqConfig` validates `BaseUrl`, `Token`, and `Organization`
  via data annotations + `ValidateOnStart()`.

## Tests And Docs
- There is no dedicated test project yet; if one is added, prefer `Ph.CultureHq.Tests` and
  cover the limit clamp, the status→outcome mapping, and the wire-DTO→snapshot mapping.
- Keep `README.md` aligned with the configuration keys and the back-office error contract.
