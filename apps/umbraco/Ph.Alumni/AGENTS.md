# AGENTS.md - Ph.Alumni

## Purpose
The Alumni feature: a parallel auth + storage pipeline for ex-employees that
sits alongside (not on top of) Umbraco's native Members section. Validates
that a flat custom table (`hdAlumni`) backs a faster admin UI than
`IMemberService` at scale, then layers profile / tags / historical teams /
member directory on top.

## Boundaries
- Owns:
  - `hdAlumni` + `hdAlumniTag` + `hdAlumniHistoricalTeam` tables, DAL, migrations
  - Alumni back-office Section (Members + Access Requests trees) and its admin API
  - Public Content-API surface for alumni: `alumni/access-requests`, `alumni/auth/*` (activation, forgot/reset/change password), `alumni/profile`, `alumni/tags`, `alumni/teams`, `alumni/directory`
  - Member-cookie / member-service bridge that lets Umbraco's native Restrict Public Access gate alumni-bearing requests
  - Email service (admin notification on submit, activation email on approve, password-reset email on forgot-password)
  - Best-effort OpenIddict token revocation on password reset / change (via `IAlumniTokenRevoker`)
- Does NOT own:
  - Regular Umbraco member auth — that's `Ph.ContentApi.Auth`
  - The headless front-end alumni pages (HappydanceDev/Base)
  - Editor-managed copy — that lives in CMS content nodes
- Does NOT depend on `Ph.ContentApi` implementation. Project references are limited to `Ph.BasePackage`, `Ph.ContentApi.Contracts` (for `ApiControllerBase` + route attributes), and `Ph.Modules`.

## Rules
- Historical-team membership is admin-assigned only. The public profile API exposes self-service editing of `tagKeys` but never `historicalTeamKeys`; `SetHistoricalTeamsForAlumni` lives on `AlumniAdminController` (back-office) by design. Do not add a public endpoint for it.
- Alumni claims live behind the bearer (`OpenIddictValidation`) AND the member-cookie bridge. Routes intended for alumni use `[AlumniAccess]`; routes that must work for any signed-in member (alumni or Umbraco native) use the standard `[ApiAccess]` + cookie path. Do not bypass either.
- Activation and password-reset token signing keys are validated at startup; never fall back to a hardcoded default. They are separate keys on purpose (defence in depth, and the version prefixes `v1` vs `r1` prevent token-purpose confusion).
- Password-reset tokens bind to the alumni's current `PasswordHash` via the HMAC input (`AlumniHmacTokenSigner`). Once the password changes, every outstanding reset link stops verifying. Do not change this without replacing it with an equivalent invalidation mechanism (e.g. an explicit security-stamp column).
- The forgot-password endpoint is anti-enumerating: every branch must return `202 Accepted` with an identical body. Per-row cooldown (`hdAlumni.LastPasswordResetRequestedAt`) bounds abuse without leaking via the response.

## Configuration
- Local secrets in `appsettings.Local.json`, both ≥32 chars and both validated at startup:
  - `PhCreative:Alumni:Auth:ActivationTokenSigningKey`
  - `PhCreative:Alumni:Auth:PasswordResetTokenSigningKey`
- Optional tuning: `PasswordResetTokenLifetime` (default 1h), `PasswordResetRequestCooldown` (default 60s).
- Editor content: maintained via Umbraco back-office on the `alumniSettings` (singleton; parents `alumniTagFolder`), `alumniActivationPage`, and `alumniPasswordResetPage` content nodes, plus the `Historical Teams` listing.

## Folder Structure
| Folder | Purpose |
|---|---|
| `Api` | Public Content-API controllers (alumni-bearer, API-key, or anonymous) + the `AcceptLanguage` helper they share. URL prefix `/umbraco/hd/api/v1/alumni/…` |
| `Auth` | Activation tokens, password hashing, `[AlumniAccess]` policy, OAuth client seeding, sign-in manager, `AlumniAuthSettings` (options pattern, validated at startup), claims, `IClock` |
| `BackOffice` | Umbraco-cookie-authed controllers + Section / tree definitions. URL prefix `/umbraco/backoffice/Ph/…` |
| `Bridge` | `AlumniMemberManager` / `IMemberService` decorator that projects alumni into Umbraco's native member surface |
| `Composing` | `AlumniComposer` — DI registrations, OpenIddict server extensions, OAuth client seeding |
| `Content` | Umbraco published content models for the alumni pages, settings node, and tag taxonomy (`AlumniSettings`, `AlumniTag`, `AlumniTagFolder`, `AlumniHomePage`, `AlumniActivationPage`, `AlumniLoginPage`, `AlumniProfilePage`, `AlumniRequestAccessPage`) |
| `Data` | NPoco POCOs, `IAlumniDataAccess` + impl (uses `IScopeProvider` directly), migrations (currently `V_001_CreateAlumniTables` only) |
| `Models` | DTOs shared between the two controller surfaces |
| `Services` | Email, tag, historical-team, directory, access-request services. The OAuth client seeder lives in `Auth/AlumniOAuthClientSeeder`. |
| `postman` | Postman collection (`alumni-bridge.postman_collection.json`) exercising the alumni auth + bridge flow end-to-end (login, refresh, bearer, revoke, access-request + activation) |
