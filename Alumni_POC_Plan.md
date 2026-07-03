# Alumni POC — Plan & Continuation Notes

**Companion to**: [`Allumni_V1_Dev_Brief.pdf`](Allumni_V1_Dev_Brief.pdf)
**Branch**: `feature/alumni`
**Last working session**: 2026-05-05

---

## 1. Where we are

### ✅ Done — auth foundation

The auth piece (the brief calls it "the actual build") is complete and verified working end-to-end.

| Capability | Status | Verified by |
|---|---|---|
| OAuth 2.0 authorize/token/revoke endpoints | ✅ | Postman flow with PKCE |
| `/member/me` (bearer token authenticated) | ✅ | 200 with member info |
| Username/password login form | ✅ | Login → cookie → authorize redirect |
| Microsoft Entra ID SSO | ✅ | Verified end-to-end |
| Okta SSO | ✅ | Verified end-to-end |
| Member auto-provisioning from IdP | ✅ | Via `MemberProvisioningService` |
| Public Access content gating with bearer token | ✅ | `/content/item/en/data-protection` |

### ✅ Done — code organization

- Auth code extracted from `Ph.ContentApi` into a dedicated **Razor Class Library**: [`Ph.ContentApi.Auth`](apps/umbraco/Ph.ContentApi.Auth/)
- Project includes: configuration, controllers, services, composer, login view, AGENTS.md/CLAUDE.md
- `Ph.ContentApi` references it (for `IContentApiMemberAccessService` used in content gating)
- `Ph.Umbraco.Web` references it directly so the RCL views (login page) are picked up
- Config moved to top-level JSON path: `PhCreative:MemberAuth` (was `PhCreative:ContentApi:MemberAuth`)

### 🔄 What's left — Alumni-specific features

Everything below is net-new Alumni work, layered on top of the working auth foundation.

---

## 2. Architecture decisions (already made, do not revisit)

From the brief and what we've built:

1. **Alumni ships as a feature-flagged module/package extending Base, not a separate codebase.** Same pattern as the jobs SDK. Nothing renders unless the feature flag is on.
2. **Member storage = Umbraco members** (consistent with Entain). No separate user store.
3. **Auth = OAuth 2.0 + PKCE + OpenIddict** with Microsoft Entra + Okta SSO. Done — don't rebuild.
4. **OpenIddict reuses Umbraco's existing server** (configured by `AddDeliveryApi` → `AddUmbracoOpenIddict`). We extend it for member endpoints rather than running a separate server.
5. **Tokens are reference tokens** (43-char opaque IDs), DataProtection-encrypted, validated via DB lookup (`EnableTokenEntryValidation`).

### Project layout (target)

```
apps/umbraco/
├── Ph.ContentApi              # Generic content API (existing)
├── Ph.ContentApi.Auth         # Auth + member access (DONE)
├── Ph.ContentApi.Contracts    # Shared API contracts (existing)
└── Ph.Alumni                  # ← TO CREATE — Alumni-specific blocks/endpoints
```

`Ph.Alumni` will:
- Reference `Ph.ContentApi.Auth` (for member identity)
- Reference `Ph.ContentApi.Contracts` (for `ApiControllerBase`, route attributes)
- Reference `Ph.Modules` (for content models, blocks)
- NOT reference `Ph.ContentApi` (to keep it independent of the content API implementation)

---

## 3. POC scope — phases in recommended order

### Phase 1 — Member type extension + Profile editor (≈2 days) **← START HERE**

**Why first**: smallest meaningful slice that proves the Alumni-specific data path. Every other feature needs profile fields to exist first. Establishes the read/write API pattern we'll reuse.

#### 1.1 Create `Ph.Alumni` project (~½ day)

- New RCL: `apps/umbraco/Ph.Alumni/Ph.Alumni.csproj`
- Same SDK pattern as `Ph.ContentApi.Auth` (`Microsoft.NET.Sdk.Razor`)
- Add to `Base-Backend.sln`
- Project references: `Ph.BasePackage`, `Ph.ContentApi.Contracts`, `Ph.ContentApi.Auth`, `Ph.Modules`
- Folders: `Configuration/`, `Controllers/`, `Services/`, `Composing/`, `Models/`
- Add `AGENTS.md` + `CLAUDE.md` (see Phase 0 template below)
- Reference `Ph.Alumni` from `Ph.Umbraco.Web`

#### 1.2 Feature flag (`AlumniSettings`) (~½ day)

Config class in `Ph.Alumni.Configuration.AlumniSettings`:

```json
{
  "PhCreative": {
    "Alumni": {
      "Enabled": false,
      "DefaultMemberType": "Member",
      "AccessRequestEmailTo": "admin@example.com"
    }
  }
}
```

- `AlumniComposer` reads this and short-circuits all Alumni registrations if `Enabled == false`
- Pattern modeled on `MemberAuthComposer.Compose` — bind config, `AddOptions<AlumniSettings>().ValidateDataAnnotations().ValidateOnStart()`, then conditional registration
- Add `Alumni:Enabled = true` to `appsettings.Local.json` for local testing

#### 1.3 Extend Member doc type in back-office (~½ day, mostly clicking)

Add to the existing `Member` document type in Umbraco back-office:

| Alias | Type | Notes |
|---|---|---|
| `lastPosition` | Textstring | |
| `location` | Textstring | |
| `biography` | Textarea / Rich Text | |
| `videoUrl` | Textstring | URL to embed |
| `linkUrl` | Textstring | Personal/professional link |
| `interests` | Multinode tree picker | Points at the Alumni Tags tree (Phase 2) — for now, allow tag selection from a flat list |

uSync should pick this up. Flag if uSync export needs running.

#### 1.4 Profile API endpoints (~1 day)

Two endpoints in `Ph.Alumni.Controllers.ProfileController`:

```
GET   /umbraco/hd/api/v1/alumni/profile         → returns current member's profile
PATCH /umbraco/hd/api/v1/alumni/profile         → updates own profile
```

**Auth**: both require bearer token. Use `[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]` exactly like `MemberAuthApiController.GetCurrentMember`.

**Service**: `IAlumniProfileService` with:
- `Task<AlumniProfileDto> GetProfileAsync(MemberIdentityUser member)`
- `Task<AlumniProfileDto> UpdateProfileAsync(MemberIdentityUser member, AlumniProfileDto dto)`

**DTO**: `AlumniProfileDto` with the fields above. Members can only edit *their own* profile — service enforces this via the authenticated member's key.

**Validation**:
- URL fields: validate via `Uri.TryCreate`
- Biography: max length (e.g. 5000 chars)
- Don't trust client-side validation alone

#### 1.5 Acceptance criteria

- [ ] Auth flow → bearer token → `GET /alumni/profile` → 200 with current values
- [ ] `PATCH` updates fields → `GET` returns new values
- [ ] Without bearer → 401
- [ ] Bearer for member A, attempting to mutate member B's profile → 403 (or service simply scopes to authenticated member's key — preferred)
- [ ] Feature flag off → all alumni endpoints return 404 / not registered

---

### Phase 2 — Tag taxonomy (≈1 day)

**Goal**: customer admin defines available tags; members select from them; tags are searchable.

- New content tree node "Alumni Tags" under root (or use Umbraco data type `Multinode Tree Picker` pointing at a folder of `AlumniTag` doc types)
- Wire `interests` field on Member doc type to this tree
- API endpoint `GET /alumni/tags` returns flat list (anonymous OK — public taxonomy)
- Test: edit a member's interests via the back-office, retrieve via `/alumni/profile` to verify tags surface

---

### Phase 3 — Access request flow (≈2-3 days)

**Goal**: ex-employee submits name + last position + email → admin approval → activation email → member is provisioned.

#### 3.1 Public access-request form endpoint

```
POST /umbraco/hd/api/v1/alumni/access-request
```

`[AllowAnonymous]` — public. Body: `{ name, lastPosition, email }`.

Behavior:
- Create an unpublished content node `AccessRequest` (new doc type) under a hidden "Access Requests" folder in the content tree
- Fields: `requesterName`, `lastPosition`, `email`, `status` (Pending/Approved/Rejected), `submittedAt`
- Send notification email to admin (use existing SMTP config; template in `Ph.Alumni`)
- Return 202 Accepted

#### 3.2 Back-office approval action

Either:
- A custom dashboard / section in back-office (more work), OR
- A simple "Approve" property editor / button on the AccessRequest doc type that triggers a background handler when the node is moved to "Approved" status

When approved:
- Call `IMemberProvisioningService.FindOrCreateMemberAsync` with a synthetic `OidcValidationResult` containing email + name
- Send activation email with a one-time activation link (e.g. password-reset-style link) so the member can set their password
- Mark request status = Approved

#### 3.3 Activation page

Member clicks activation link → simple front-end page (or Razor view) → sets password → can log in via username/password.

Could be a Razor view in `Ph.Alumni/Views/Alumni/Activate.cshtml` matching the pattern of the existing login view.

#### 3.4 Acceptance criteria

- [ ] Public POST creates a content node, admin gets email
- [ ] Approval triggers member creation + activation email
- [ ] Activation link → password set → login works
- [ ] Existing email tries to register again → 409 or graceful "already a member"
- [ ] Rate-limit the public POST to prevent abuse (1 per email per hour)

---

### Phase 4 — Historical Teams + Member directory (≈2 days)

**Goal**: "who has been in this team" pages with content blocks for enrichment + browsable member directory.

#### 4.1 Historical Team doc type

- New doc type `AlumniHistoricalTeam` (distinct from existing `Team` in Base — different concept)
- Fields:
  - Standard content (name, description, hero image)
  - `members` (Multinode picker selecting Members)
  - `blocks` (Block List — accepts existing content blocks for enrichment, same pattern as job detail)
- Lives under "Alumni Teams" content folder

#### 4.2 Endpoints

```
GET /alumni/teams                        → list all teams
GET /alumni/teams/{slug}                 → team detail with content blocks rendered
GET /alumni/teams/{slug}/members         → members of this team (paged)
GET /alumni/members?team=...&tag=...     → member directory with filters
GET /alumni/members/{key}                → single member profile (for modal viewer)
```

All gated by bearer token.

#### 4.3 Profile viewer is a modal, not a route

Per the brief: profile viewer renders as a modal from team and member listings. So `/alumni/members/{key}` returns the same shape as `/alumni/profile` (minus editable hints). The front-end opens it as a modal — no separate page route.

---

### Phase 5 — XML feed disable for Alumni tenants (≈½ day)

When `Alumni:Enabled == true`, disable the XML job feed output by default at the builder level. Touch `Ph.JobsBoard` config or wherever the feed is rendered. The brief calls this out specifically — internal postings shouldn't be publicly distributed.

---

## 4. Out of scope for POC (V1, not POC)

These are in the brief but defer for now:

- Member-to-member messaging (`/alumni/contact`) — needs abuse + rate-limiting design
- Share-with-ex-colleague invite tracking — open decision: tracked link vs templated email
- Notifications (in-app vs email triggers) — open decision in the brief
- Configurable landing-page widgets — pin which widgets ship in V1 before designing
- Multilingual scope — open decision: which languages, who provides translations
- Search Teams page (out of scope per brief)
- Impersonation (out of scope per brief)

---

## 5. Open decisions from the brief (still need answers)

From the brief's "Open decisions" section. Some are now resolved by the auth work:

| Decision | Status | Note |
|---|---|---|
| Member storage (Umbraco members vs separate) | ✅ Resolved | Umbraco members — already implemented |
| Tag taxonomy storage and admin UI | ❓ Open | Recommendation: content tree under root, edited as content. Confirm with Roy. |
| Notification system (in-app vs email) | ❓ Open | Defer — flag if it blocks Phase 1 (it shouldn't) |
| Share-with-colleague (tracked link vs email) | ❓ Open | Recommend tracked link — only way to measure community growth |
| Multilingual scope for V1 | ❓ Open | **Decide before Phase 4**. Affects doc type variant config. |

---

## 6. Gotchas / lessons learned (from auth setup) — don't repeat these

These bit us during the auth phase. Apply them up front in Phase 1+:

### 6.1 Member-gated endpoints need explicit auth scheme

```csharp
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
```

Without this, no scheme runs on the request, `HttpContext.User` is anonymous, and any service that reads `User` returns null → 401.

For endpoints that **don't** have `[Authorize]` but still need to *optionally* identify the member (e.g. content endpoints with `[ApiAccess]`), use `IContentApiAuthService.GetCurrentMemberAsync()` — it now does an explicit `AuthenticateAsync(scheme)` to read the bearer token without `[Authorize]`.

### 6.2 `[ApiAccess]` filter understands authenticated members

[ApiAccessAttribute.cs](apps/umbraco/Ph.ContentApi.Contracts/Attributes/ApiAccessAttribute.cs) skips the API key check when:
- The endpoint has `[AllowAnonymous]`, OR
- `User.IsAuthenticated == true` AND has the OpenIddict `sub` claim (meaning a valid bearer token)

So an authenticated member doesn't need to also send the API key. Useful when designing public-vs-member endpoints.

### 6.3 Don't set `DefaultAuthenticateScheme` globally

We tried setting `DefaultAuthenticateScheme = OpenIddictValidation` and it broke cookie-based member sign-in (the login flow loops). Auth schemes should be **per-endpoint via `[Authorize(scheme = ...)]`**, not global defaults.

### 6.4 IdP redirect URIs are registered externally

These are registered in Azure Portal + Okta admin console — don't rename them:
- Microsoft callback: `/umbraco/hd/auth/signin-microsoft-member`
- Okta callback: `/umbraco/hd/auth/signin-okta-member`

These are configured in [`MemberAuthComposer.ConfigureExternalOidcProviders`](apps/umbraco/Ph.ContentApi.Auth/Composing/MemberAuthComposer.cs).

### 6.5 OpenIddict validation is configured by `AddDeliveryApi`

Don't re-add `AddOpenIddict().AddValidation(...)` in `Ph.Alumni`. Umbraco's `AddDeliveryApi()` (called in [Program.cs:100](apps/umbraco/Ph.Umbraco.Web/Program.cs#L100)) already configures validation with `UseLocalServer + UseAspNetCore + EnableTokenEntryValidation + UseDataProtection` — exactly what we need.

### 6.6 Config path migration done

Old: `PhCreative:ContentApi:MemberAuth`
New: `PhCreative:MemberAuth`

Both `appsettings.json` and `appsettings.Local.json` were updated. Don't revert.

---

## 7. Test member + IdP details (local dev)

These are working in `appsettings.Local.json` (gitignored) and Azure Portal / Okta console:

- **Test member**: `paulo.samson@happydance.love` (set during auth verification)
- **OAuth client**: `umbraco-member` (auto-seeded by `SeedOAuthClientHandler` on app startup)
- **Allowed redirect URIs** (in Local.json):
  - `http://localhost:3000/auth/callback`
- **PKCE test pair** (RFC 7636 well-known):
  - verifier: `dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk`
  - challenge: `E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM`
  - method: `S256`
- **Local app URL**: `https://localhost:44377`
- **Database**: `HeadlessBase_v13_Dev` on `localhost`

### Auth flow URL (for browser testing)

```
https://localhost:44377/umbraco/hd/api/v1/oauth2/authorize?client_id=umbraco-member&redirect_uri=http://localhost:3000/auth/callback&response_type=code&code_challenge=E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM&code_challenge_method=S256&scope=openid%20offline_access&state=test123
```

After login, browser lands on `localhost:3000/auth/callback?code=...` (will fail to load if no front-end running, but the `code` is in the URL bar — copy it for the token exchange).

---

## 8. Phase 0 template — `Ph.Alumni/AGENTS.md`

When creating the `Ph.Alumni` project, use this template (matches `Ph.ContentApi.Auth/AGENTS.md`):

```markdown
# AGENTS.md - Ph.Alumni

## Purpose
Alumni community feature module — profile editing, historical teams, member directory,
access request flow. Layered on top of Ph.ContentApi.Auth's member identity.

## What
- Alumni-specific API endpoints under `/umbraco/hd/api/v1/alumni/*`
- Member profile read/write
- Historical team doc type + endpoints
- Access request public form + back-office approval
- Razor Class Library: ships any UI views (e.g. activation page) with the module

## Boundaries
- Alumni-specific behavior only. Generic auth/member identity belongs in Ph.ContentApi.Auth.
- Generic content models and blocks belong in Ph.Modules.
- Don't depend on Ph.ContentApi (the implementation project). Use Ph.ContentApi.Contracts for shared types.

## Rules
- All Alumni features gated by Alumni:Enabled feature flag — if false, nothing registers.
- Member-only endpoints use [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)].
- Public endpoints use [AllowAnonymous] (which also skips the [ApiAccess] API key check).
- Don't re-configure OpenIddict — Umbraco's AddDeliveryApi already does it.

## Configuration
JSON path: PhCreative:Alumni
Bound to AlumniSettings.

## Folder Structure
| Folder | Purpose |
|---|---|
| Configuration | Settings classes |
| Controllers | API endpoints |
| Services | Business logic |
| Models | DTOs and view models |
| Composing | DI registration + feature flag check |
| Views | RCL views (e.g. activation page) |

## Related Projects
- Ph.ContentApi.Auth — member identity and access checks
- Ph.ContentApi.Contracts — base controller, route attributes, ApiAccess filter
- Ph.Modules — shared content models
```

---

## 9. References

- Brief: [`Allumni_V1_Dev_Brief.pdf`](Allumni_V1_Dev_Brief.pdf)
- Auth project: [`apps/umbraco/Ph.ContentApi.Auth/`](apps/umbraco/Ph.ContentApi.Auth/)
- Auth README (developer guide): [`apps/umbraco/Ph.ContentApi.Auth/README.md`](apps/umbraco/Ph.ContentApi.Auth/README.md)
- Umbraco's OpenIddict setup (verified pattern): `c:\_Work\CommunityPackages\Umbraco-CMS\src\Umbraco.Cms.Api.Common\DependencyInjection\UmbracoBuilderAuthExtensions.cs`
- Repo CLAUDE.md: [`CLAUDE.md`](CLAUDE.md)
- Solution: [`apps/umbraco/Base-Backend.sln`](apps/umbraco/Base-Backend.sln)

---

## 10. Resume checklist for next session

When you pick this back up:

1. [ ] `git status` — confirm `feature/alumni` branch, no in-progress local changes
2. [ ] Pull latest, rebuild: `dotnet build apps/umbraco/Base-Backend.sln`
3. [ ] Smoke-test auth still works: hit `/oauth2/authorize` URL above, log in, then `/member/me` with the bearer token → expect 200
4. [ ] Read this file's Phase 1 section
5. [ ] Confirm with team: tag taxonomy storage decision (§5) — needed before Phase 2 starts; doesn't block Phase 1
6. [ ] Start Phase 1.1: scaffold `Ph.Alumni` project

If Phase 1 is already done, skip to Phase 2.

---

## 11. Timeline check

Brief says 11 weeks to UAT. Auth work consumed ~1 week. Recommended remaining slice:

| Phase | Days | Cumulative |
|---|---|---|
| Phase 1 — Profile editor | 2 | 2 |
| Phase 2 — Tag taxonomy | 1 | 3 |
| Phase 3 — Access request flow | 2-3 | 5-6 |
| Phase 4 — Teams + directory | 2 | 7-8 |
| Phase 5 — XML feed disable | 0.5 | 8 |
| Buffer / design integration | 2-3 | 10-11 |

Comfortable inside the brief's 11-week window for the POC scope. Tighter if SSO needs further IdP work or if open decisions in §5 drag.
