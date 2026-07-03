# AGENTS.md - Ph.ContentApi.Auth.Abstractions

Contract boundary for the member authentication subsystem of the HD Content API.

## Purpose

Decouples auth-related contracts (user store, access service, claim DTOs) from
the implementing project (`Ph.ContentApi.Auth`). Allows multiple stores
(Umbraco Members for back-office and legacy callers, `PhAlumni` custom table
for alumni) to coexist behind the same interfaces.

## What Belongs Here

- `IMemberUser` — marker for stored user records
- `IMemberUserStore<TUser>` — find / validate / create / claims
- `IMemberAccessService` — "is allowed to access" decisions used by auth filters
- DTOs / value objects for the contracts (e.g., `ExternalIdpResult`, `MemberClaim`)

## What Does NOT Belong Here

- Concrete store implementations (those live in `Ph.ContentApi.Auth` for
  Umbraco Members, `Ph.Alumni` for alumni)
- OpenIddict configuration, OAuth controllers, sign-in flows
- Razor views, AngularJS plugins
- DI composition

## Dependency Discipline

Keep this project dependency-light. Currently only `Microsoft.AspNetCore.App`
framework reference for `HttpContext` in `IMemberAccessService`. No NPoco,
no Umbraco.Cms, no concrete service references.

## Implementations

- `Ph.ContentApi.Auth` — Umbraco Members backing
- `Ph.Alumni` — custom `PhAlumni` table backing
