# Ph.Alumni

Parallel auth and storage pipeline for ex-employees ("alumni"), sitting alongside Umbraco's native Members section rather than on top of it.

The feature validates that a flat custom table (`hdAlumni`) backs a faster admin UI than `IMemberService` at scale, then layers profile, tags, historical teams, and a member directory on top.

## Table of Contents

- [Overview](#overview)
- [Architecture](#architecture)
- [Configuration](#configuration)
- [Data Model](#data-model)
- [API Endpoints](#api-endpoints)
- [Member Bridge](#member-bridge)
- [Back-Office](#back-office)
- [Email](#email)
- [Local Development](#local-development)
- [Testing](#testing)
- [File Structure](#file-structure)

---

## Overview

Alumni are people the organisation wants to keep in contact with after they leave: ex-employees who can recommend candidates, return as boomerangs, mentor current staff, or attend alumni events. They are not Umbraco members and not employees, but the public site needs to authenticate them, gate alumni-only content for them, and let admins manage them.

This project owns:

- The `hdAlumni`, `hdAlumniTag`, and `hdAlumniHistoricalTeam` tables, DAL, and migrations.
- A back-office Section with two trees: Members (alumni directory) and Access Requests (the admin approval queue).
- A public Content API surface (`/umbraco/hd/api/v1/alumni/*`) for sign-up, sign-in, profile editing, tag listing, historical-team listing, and directory search.
- A member-cookie and member-service bridge that lets Umbraco's native Restrict Public Access feature gate alumni-bearing requests without writing alumni rows into `cmsMember`.
- The email side: admin notification on access request, activation email on approval.

This project does NOT own:

- Regular Umbraco member auth (that's `Ph.ContentApi.Auth`).
- The headless front-end alumni pages (that's the [`HappydanceDev/Base`](https://github.com/HappydanceDev/Base) repo).
- Editor-managed copy (that lives in CMS content nodes).

---

## Architecture

### Two parallel auth surfaces

```
┌──────────────────────────────────────────────────────────────────┐
│                         Public Content API                        │
│                                                                   │
│  Alumni endpoints                Native member endpoints          │
│  /alumni/auth/*                  /member/* + /oauth2/*            │
│  /alumni/profile                                                  │
│  /alumni/tags                                                     │
│  /alumni/teams                                                    │
│  /alumni/directory                                                │
│  /alumni/access-requests         ← server-to-server (API key)    │
│           │                                                       │
│           ▼                                                       │
│  ┌────────────────────┐          ┌────────────────────┐           │
│  │ IAlumniLoginService│          │ IMemberSignInMgr   │           │
│  │ (alumni password)  │          │ (Umbraco identity) │           │
│  └─────────┬──────────┘          └─────────┬──────────┘           │
│            │                               │                      │
│            ▼                               ▼                      │
│  ┌────────────────────────────────────────────────────┐           │
│  │            OpenIddict (shared OAuth2 server)        │           │
│  │      /umbraco/hd/api/v1/oauth2/token (password)     │           │
│  │      /umbraco/hd/api/v1/oauth2/revoke               │           │
│  └────────────────────┬───────────────────────────────┘           │
│                       │                                           │
│  Access token (Bearer) with role = "Alumni Members"               │
│  or member group(s)                                               │
└───────────────────────┼───────────────────────────────────────────┘
                        │
                        ▼
┌──────────────────────────────────────────────────────────────────┐
│            Member-service bridge (this project)                   │
│                                                                   │
│  AlumniMemberServiceDecorator   wraps Umbraco's IMemberService    │
│  AlumniMemberManager            wraps IMemberManager              │
│  AlumniMemberSignInManager      wraps IMemberSignInManager        │
│                                                                   │
│  GetByKey / GetByUsername / GetByEmail / GetAllRoles project      │
│  alumni rows into a synthetic IMember (negative id-space).        │
│  Lookups by id space and roles route to the alumni DAL.           │
└──────────────────────────────────────────────────────────────────┘
                        │
                        ▼
┌──────────────────────────────────────────────────────────────────┐
│                       Storage (SQL Server)                        │
│                                                                   │
│  hdAlumni                  identity, profile, lifecycle, prefs    │
│  hdAlumniTag               join: alumni → alumniTag content node  │
│  hdAlumniHistoricalTeam    join: alumni → team node               │
└──────────────────────────────────────────────────────────────────┘
```

### Why a parallel pipeline?

Umbraco's `IMemberService` and `cmsMember` schema were not built for the volume and admin ergonomics this feature needs: a flat table with the few columns alumni admins actually care about loads orders of magnitude faster than the property-bag layout `IMemberService` exposes. Alumni rows therefore live in `hdAlumni`, never in `cmsMember`.

Authentication still has to plug into the same OAuth2 / cookie identity surface real members use, otherwise Umbraco's Restrict Public Access cannot gate alumni-bearing requests. The bridge classes in [`Bridge/`](Bridge/) project alumni rows into the shape Umbraco's identity stack expects, so the gate works without writing alumni rows into the member tables.

---

## Configuration

### Feature flag (required)

```jsonc
{
  "PhCreative": {
    "Features": {
      "Alumni": true
    }
  }
}
```

When `false` (or missing), the composer no-ops: no migrations run, no API endpoints register, no DI swaps happen, and the back-office section disappears.

### Auth settings

In `appsettings.Local.json` (not committed):

```jsonc
{
  "PhCreative": {
    "Alumni": {
      "Auth": {
        "ActivationTokenSigningKey": "<at least 32 characters of high-entropy random>",
        "ActivationTokenLifetimeHours": 72,
        "PasswordResetTokenSigningKey": "<at least 32 characters of high-entropy random, distinct from activation>",
        "PasswordResetTokenLifetime": "01:00:00",
        "PasswordResetRequestCooldown": "00:01:00",
        "FailedAttemptsBeforeLockout": 10
      }
    }
  }
}
```

Both signing keys are validated at startup (length and presence) via `ValidateDataAnnotations().ValidateOnStart()`. There is no hard-coded fallback. A missing or short key fails the app boot. The two keys are intentionally separate so a leak of one cannot mint tokens for the other flow; the `v1` (activate) vs `r1` (reset) version prefixes provide a second layer of cross-purpose isolation.

### Content nodes (editor-managed)

| Content type alias | Where | Purpose |
|---|---|---|
| `alumniSettings` | Singleton, parent of the tag taxonomy | Hosts the email-template references (activation, admin notification, password reset), the activation- and reset-page references, and the umbrella alumni copy. |
| `alumniActivationPage` | Anywhere in the tree | Page rendered when an alumni clicks their activation link. The bridge passes `?email=…&token=…` to it. |
| `alumniPasswordResetPage` | Anywhere in the tree | Page rendered when an alumni clicks their password-reset link. The bridge passes `?email=…&token=…` to it. Mirrors the activation page (success / expired / invalid states). |
| `alumniLoginPage` / `alumniProfilePage` / `alumniHomePage` / `alumniRequestAccessPage` | Anywhere | Public-facing pages. The front-end renders these. |
| `alumniTagFolder` | Child of `alumniSettings` | Folder for the tag taxonomy. |
| `alumniTag` | Children of `alumniTagFolder` | Each represents a self-service tag an alumni can apply to their profile. |
| `team` (existing site doc type, not owned by Ph.Alumni) | Anywhere | Each represents a team an alumni can be marked as historically belonging to. Assigned by admins only via the back-office picker. |

### OAuth client

`AlumniOAuthClientSeeder` runs on application start and is **registered unconditionally**, even when the feature flag is off. This is intentional: when the feature is toggled off the seeder cleans up its seeded OpenIddict client row, so a stale client doesn't leave the password-grant endpoint reachable for a feature that's no longer wired up.

---

## Data Model

Three tables, all created by [`V_001_CreateAlumniTables.cs`](Data/Migrations/V_001_CreateAlumniTables.cs):

### `hdAlumni`

One row per alumni. Identity, profile, lifecycle, preferred culture.

| Column | Type | Notes |
|---|---|---|
| `Id` | `int` (PK, identity) | Negated into the synthetic member-space id (`-Id`) when projected into Umbraco. |
| `Key` | `uniqueidentifier`, unique | Carried as the OAuth `sub` claim and the cookie principal's key. |
| `Email` | `nvarchar`, unique (case-sensitive on SQL Server's default collation; case-insensitive on the default ASCII collation) | Login identifier. |
| `FirstName`, `LastName`, `LastPosition` | `nvarchar` | Display fields. |
| `PasswordHash` | `nvarchar` | ASP.NET Core `PasswordHasher` output. |
| `Status` | `tinyint` | `AlumniStatus` enum: `PendingApproval`, `Active`, `LockedOut`, `Disabled`. |
| `Reason` | `nvarchar?` | Captured at access-request time; cleared on activation. |
| `PreferredCulture` | `nvarchar?` | Captured from `Accept-Language` at submit. Drives email locale. |
| `FailedAttempts`, `LastLoginAt` | `int`, `datetime?` | Lockout bookkeeping. |
| `CreatedAt`, `UpdatedAt` | `datetime` | Set via `IClock` (so tests can pin time). |

### `hdAlumniTag` and `hdAlumniHistoricalTeam`

Join tables.

| Column | Type | Notes |
|---|---|---|
| `AlumniId` | `int` (FK → `hdAlumni.Id`, cascade) | |
| `TagKey` / `TeamKey` | `uniqueidentifier` | **Soft** reference to the corresponding Umbraco content node's `Key`. Orphans are filtered out at resolve time, not enforced at the DB. |
| `CreatedAt` | `datetime` | Set via `IClock`. |

Tags are self-service (alumni edit their own via `/alumni/profile`). Historical teams are admin-assigned only (set via the back-office; there's no public endpoint).

---

## API Endpoints

All public routes live under `/umbraco/hd/api/v1/`.

### Server-to-server (Content API key)

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `alumni/access-requests` | Submit an access request. Captures email, names, optional reason, and `Accept-Language`. Sends an admin notification email. Gated by the inherited `[ApiAccess]` filter on `ApiControllerBase` — the Next.js front-end proxies user submissions server-side with the standard `Api-Key` header. Not exposed for direct browser calls. |

### Anonymous

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `alumni/auth/activate/validate` | Inspect an activation link without consuming it (for the front-end to render the right state). Token + email travel in the JSON body so they do not leak into URLs, browser history, or proxy logs. |
| POST | `alumni/auth/activate` | Exchange an activation token (from the admin-approval email) for an OAuth password the alumni then sets. |
| POST | `alumni/auth/forgot-password` | Trigger a password-reset email. Always returns `202 Accepted` regardless of whether the email is known, the account is in a resettable state, or the per-row cooldown is in force. Anti-enumeration is the entire point of the endpoint. |
| POST | `alumni/auth/reset-password/validate` | Inspect a reset link without consuming it. Same POST-body posture and reason-code shape as the activation validate path. |
| POST | `alumni/auth/reset-password` | Consume a reset token and set a new password. Clears `FailedAttempts`, flips `LockedOut` back to `Active`, and revokes outstanding OpenIddict tokens for the alumni's `sub`. |
| POST | `oauth2/token` (password grant, `client_id=alumni`) | Issue access + refresh tokens. The credential check goes through `IAlumniLoginService` (not `IMemberSignInManager` for native members). |
| POST | `oauth2/revoke` | Standard OAuth2 revoke. |

### Bearer-authenticated (`[AlumniAccess]`)

| Method | Endpoint | Purpose |
|---|---|---|
| GET / PATCH | `alumni/profile` | Read / edit own profile. Self-service editing covers `firstName`, `lastName`, `lastPosition`, `preferredCulture`, and `tagKeys`. `historicalTeamKeys` is **not** exposed here. |
| POST | `alumni/auth/change-password` | Authenticated change-password. Requires the current password (defence in depth against session-hijack scenarios) and the new password. On success the OpenIddict tokens for this subject are revoked, so the caller logs in again with the new password. |
| GET | `alumni/tags` | Tag taxonomy (the editor-managed `alumniTag` nodes). |
| GET | `alumni/teams` | Historical-team list, plus a `/counts` endpoint that returns how many active alumni each team has. |
| GET | `alumni/directory` | Search the alumni directory. Supports paging, free-text search, and tag/team filtering. Active alumni only. |

### Back-office (Umbraco cookie + `[ApiAccess]`)

Under `/umbraco/backoffice/Ph/`:

| Endpoint | Purpose |
|---|---|
| `alumniAdmin/*` | Paged listing, member detail, status transitions (approve / disable / unlock), historical-team assignment. |
| `alumniAccessRequests/*` | Approve / reject pending access requests; on approve, sends the activation email and creates the alumni row. |

---

## Member Bridge

`Ph.Alumni` replaces three of Umbraco's identity stack singletons:

| Original | Replacement | Why |
|---|---|---|
| `IMemberManager` / `MemberManager` | `AlumniMemberManager` | `GetCurrentMemberAsync` and `FindByNameAsync` project from the cookie/bearer principal when it's an alumni; otherwise the base behaviour. Used by anything that resolves "the current member". |
| `IMemberSignInManager` | `AlumniMemberSignInManager` | `CheckPasswordSignInAsync` routes through `IAlumniLoginService` when the username belongs to an alumni; real members fall through. Used by `OAuth2TokenController` during password-grant. |
| `IMemberService` | `AlumniMemberServiceDecorator` | Intercepts `GetByKey`, `GetByUsername`, `GetByEmail`, `GetAllRoles(int)`, `GetAllRoles(string)`. The other methods (`GetAll`, `Find*`, writes) are forwarded unchanged. |

### What the bridge enables

Two production flows depend on the bridge:

1. **Content API Restrict Public Access checks.** `ContentApiMemberAccessService.HasMemberAccess` calls `memberService.GetByKey(member.Key)` followed by `memberService.GetAllRoles(memberEntity.Id)`. The decorator's `GetByKey` projects the alumni into a synthetic `IMember` with a negated id (`-alumni.Id`); the projected id then flows into `GetAllRoles(int)` which resolves it back to the alumni's umbrella role ("Alumni Members"). Without these two interceptions, alumni would silently fail every Restrict Public Access role-rule match.
2. **OAuth2 token issuance.** `OAuth2TokenController` looks up the member via `memberService.GetByUsername(username) ?? memberService.GetByEmail(username)` after a successful credential check, then stamps role claims by calling `memberService.GetAllRoles(memberData.Username)`. The decorator's `GetByUsername` / `GetByEmail` projection is what makes alumni resolvable on this path; the `GetAllRoles(string)` interception is what puts the "Alumni Members" role on their access token.

### What the bridge does NOT do

The back-office Restrict Public Access "Select member" picker uses `GetAll` / `FindByUsername` / `FindByEmail`, which the decorator forwards unchanged. Alumni never appear in that picker, and that's by design: editors gate alumni-protected pages by selecting the "**Alumni Members**" Umbraco Member Group, not individual alumni. The umbrella group is auto-seeded by `AlumniMemberGroupBootstrap` at startup.

### The negated id-space

Real Umbraco members get positive `IMember.Id` values from the `cmsMember` identity column. Alumni get the alumni row's `Id` negated when projected through the bridge (`ToMemberId(42) → -42`). This keeps the two id spaces disjoint, so:

- `IMemberService.GetById(42)` for a real member can never collide with alumni 42.
- `IsAlumniIdentity(principal)` is a cheap check: parse `NameIdentifier`, return true if negative.

The helpers live as private statics on `AlumniMemberPrincipal`.

---

## Back-Office

The "Alumni" section in the Umbraco back-office contains two trees:

- **Members** (`alumniMembers`): paged directory of all alumni with status filters, free-text search, status transitions (approve / lock / disable / unlock), and historical-team assignment.
- **Access Requests** (`alumniAccessRequests`): the approval queue for incoming sign-up requests. Approving sends the activation email.

All back-office controllers require an Umbraco user cookie and pass through the `[ApiAccess]` filter. They write through the same `IAlumniDataAccess` the public API uses, so back-office writes are visible to the public API immediately.

---

## Email

Two emails:

| Email | Trigger | Recipient | Template |
|---|---|---|---|
| Admin notification | New access request submitted | Admin email (configured on the `alumniSettings` content node) | Rendered server-side, content from `alumniSettings`. |
| Activation | Admin approves an access request | The requesting alumni | Rendered server-side, locale picked from the alumni's stored `PreferredCulture`. Embeds the activation token. |
| Password reset | `POST /alumni/auth/forgot-password` for an `Active` or `LockedOut` alumni who is past the cooldown | The alumni | Rendered server-side in the alumni's `PreferredCulture`. Embeds the reset token, which expires after `PasswordResetTokenLifetime` (default 1h) and is automatically invalidated by any subsequent password change. |

`AlumniEmailService` resolves both templates against the `alumniSettings` singleton and sends via `IEmailSender`. Failures are logged but do not block the originating request (approval succeeds even if the email send fails; the audit trail in `Reason` / status transitions is the source of truth).

---

## Local Development

### Enable the feature

In `appsettings.Local.json`:

```jsonc
{
  "PhCreative": {
    "Features": {
      "Alumni": true
    },
    "Alumni": {
      "Auth": {
        "ActivationTokenSigningKey": "dev-key-please-replace-with-32-plus-chars-of-random"
      }
    }
  }
}
```

Restart the app. The migration runs on startup and creates the three tables. The "Alumni Members" Umbraco Member Group is auto-seeded.

### Seed fixtures

Create alumni rows via the production flow: `POST /umbraco/hd/api/v1/alumni/access-requests` (server-to-server with the standard Content API key in the `Api-Key` header), approve in the back-office Access Requests tree, then activate from the email link. There is no dev-only fixture-seeder endpoint.

### Exercise the bridge end-to-end

A Postman collection lives at [`postman/alumni-bridge.postman_collection.json`](postman/alumni-bridge.postman_collection.json) covering the full alumni auth + bridge flow: API-key access-request submission, admin approval, activation, password-grant login, bearer-token access of a protected page, refresh, and revoke.

---

## Testing

`Ph.Alumni.Tests` runs against an in-memory SQLite fixture (`SqliteAlumniTestFixture`) for DAL tests and pure unit tests for the bridge / claims / principal logic.

```bash
# All
dotnet test apps/umbraco/Ph.Alumni.Tests/Ph.Alumni.Tests.csproj

# One method
dotnet test apps/umbraco/Ph.Alumni.Tests/Ph.Alumni.Tests.csproj \
  --filter "FullyQualifiedName~TryBuildMemberIdentityUser_ReturnsNullWhenSubClaimUnparseable"
```

Coverage focus:

- `AlumniDataAccessTests` and `AlumniDirectoryDataAccessTests`: round-trips, paging, search, status filters, conditional joins, and ordering against real SQL.
- `AlumniMemberPrincipalTests`: cookie identity shape, the negated id-space detection, round-trip of bearer principal → `MemberIdentityUser`, fail-closed behaviour when claims are malformed.
- Auth services: password hashing, activation-token signing and lifetime, lockout window.

`IClock` is the seam for time-sensitive tests. Inject a fake clock into `AlumniDataAccess` and the auth services to pin timestamps deterministically.

---

## File Structure

```
Ph.Alumni/
├── README.md                              # This file
├── AGENTS.md / CLAUDE.md                  # Boundaries, rules, ownership
├── Api/                                   # Public Content-API controllers (alumni-bearer, API-key, or anonymous)
│   ├── AlumniAuthController.cs            # /alumni/auth/* (activate, change password)
│   ├── AlumniProfileController.cs         # /alumni/profile
│   ├── AlumniTagsController.cs            # /alumni/tags
│   ├── AlumniTeamsController.cs           # /alumni/teams, /alumni/teams/counts
│   ├── AlumniDirectoryController.cs       # /alumni/directory
│   └── AlumniAccessRequestController.cs   # /alumni/access-requests (server-to-server, API-key)
├── Auth/
│   ├── AlumniAccessAttribute.cs           # [AlumniAccess] policy attribute
│   ├── AlumniAuthSettings.cs              # IOptions class (validated at startup)
│   ├── AlumniLoginService.cs              # Credential check, lockout bookkeeping
│   ├── AlumniActivationTokenService.cs    # Sign / validate activation tokens
│   ├── AlumniActivationService.cs         # Activate alumni from token + new password
│   ├── AlumniAccessRequestService.cs      # Submit + approve/reject access requests
│   ├── AlumniPasswordService.cs           # PasswordHasher<AlumniRecord> wrapper
│   ├── AlumniMemberSignInManager.cs       # Wraps Umbraco's MemberSignInManager
│   ├── AlumniOAuthClientSeeder.cs         # Seeds the OpenIddict client row on startup
│   └── IClock.cs / SystemClock            # Time seam for tests
├── BackOffice/
│   ├── AlumniSection.cs                   # The Umbraco section
│   ├── AlumniAdminController.cs           # Members tree backing API
│   ├── AlumniAccessRequestAdminController.cs # Access Requests tree backing API
│   └── Trees/                             # Tree definitions
├── Bridge/
│   ├── AlumniMemberClaims.cs              # Single source of truth for hd_alumni:* strings + the umbrella group name
│   ├── AlumniMemberManager.cs             # Replaces IMemberManager / MemberManager
│   ├── AlumniMemberServiceDecorator.cs    # Wraps IMemberService (see "Member Bridge")
│   ├── AlumniMemberPrincipal.cs           # ClaimsIdentity ↔ MemberIdentityUser shape helpers
│   ├── AlumniMemberProjector.cs           # AlumniRecord → IMember projection + id-space helpers
│   └── AlumniMemberGroupBootstrap.cs      # Auto-seeds the "Alumni Members" Umbraco Member Group
├── Composing/
│   └── AlumniComposer.cs                  # DI registrations, OpenIddict server extensions, OAuth client seeding
├── Content/                               # Typed published-content models for the alumni pages, settings node, tag taxonomy, historical teams
├── Data/
│   ├── AlumniRecord.cs                    # NPoco POCO for hdAlumni
│   ├── AlumniTagRow.cs / AlumniHistoricalTeamRow.cs
│   ├── IAlumniDataAccess.cs / AlumniDataAccess.cs # Uses IScopeProvider directly; wraps each call in an Umbraco scope
│   └── Migrations/
│       └── V_001_CreateAlumniTables.cs    # The only migration (V1 schema)
├── Models/                                # DTOs shared between the public Content-API controllers and the back-office
├── Services/
│   ├── AlumniEmailService.cs              # Admin-notification + activation emails
│   ├── AlumniTagService.cs                # Resolves alumniTag content nodes
│   ├── AlumniHistoricalTeamService.cs     # Resolves the existing site `team` content nodes
│   └── AlumniDirectoryService.cs          # Public directory search
└── postman/
    └── alumni-bridge.postman_collection.json   # End-to-end exercise of the alumni auth + bridge flow
```
