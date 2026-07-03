# AGENTS.md - Ph.ContentApi.Auth

## Purpose

OAuth 2.0 + OIDC member authentication for the HD Content API. Layered on top of Umbraco 13's built-in OpenIddict server to issue and validate tokens for site members (distinct from back-office user authentication).

## What

- OAuth 2.0 server endpoints under `/umbraco/hd/api/v1/oauth2/*` (authorize, token, revoke, login form)
- Member API endpoints under `/umbraco/hd/api/v1/member/*` (`me`, `logout`, OIDC token exchange)
- External OIDC provider integration (Microsoft Entra ID, Okta) with auto-provisioning
- Member access service used by Content API controllers to gate Public Access content
- Razor Class Library: ships the login view + auth controllers/services together

## Boundaries

- This project owns OAuth 2.0 server wiring, OIDC provider registration, member sign-in/provisioning, and token validation.
- Do not add general Content API controllers or content serialization here; those belong in `Ph.ContentApi`.
- Do not add Alumni-specific or feature-specific blocks/models here; those belong in their feature project.
- Back-office (CMS user) authentication lives in `Ph.Modules.SSO.*` — keep it separate from member auth.

## Rules

- Preserve endpoint paths (`/umbraco/hd/api/v1/oauth2/*`, `/umbraco/hd/api/v1/member/*`) and OIDC callback paths (`/umbraco/hd/auth/signin-{provider}-member`) — these are registered with external IdPs and OAuth clients.
- Preserve authentication scheme names (`Microsoft`, `Okta`, `MemberOidcExternal`).
- Prefer `[AllowAnonymous]` to mark public auth endpoints; the `[ApiAccess]` filter in `Ph.ContentApi.Contracts` honors it as the public marker.
- Keep secrets out of `appsettings.json`; use `appsettings.Local.json` (gitignored) or the encrypted DB config provider.
- Use Umbraco's existing OpenIddict server options — do not register a separate OpenIddict instance.
- For the external OIDC providers, sign in via the temporary `MemberOidcExternal` cookie scheme; controllers read the principal from there, not from the IdP scheme directly.

## Configuration

JSON path: `PhCreative:MemberAuth` (top-level, parallel to `ContentApi`).

```json
{
  "PhCreative": {
    "MemberAuth": {
      "Enabled": true,
      "OAuth2": { "Enabled": true, "AllowedRedirectUris": [...] },
      "Microsoft": { "Enabled": false, "Authority": "...", "ClientId": "...", "ClientSecret": "..." },
      "Okta":      { "Enabled": false, "Authority": "...", "ClientId": "...", "ClientSecret": "..." }
    }
  }
}
```

`MemberAuth` itself binds to `MemberAuthSettings` (top-level switches + OAuth2 server config). Each provider sub-section binds to `OidcProviderSettings` and is read by its dedicated provider extension (`AddMicrosoftMemberAuth`, `AddOktaMemberAuth`) called from `Program.cs`. **A provider sub-section with no matching extension call is silently inert** — this is intentional, so a copy-paste config block cannot accidentally become a live provider.

## Folder Structure

| Folder | Purpose |
|---|---|
| `Configuration` | Settings classes (root + nested). Bound from `appsettings.*.json`. |
| `Services` | Auth services (sign-in, provisioning, OIDC token validation, member access checks). |
| `Controllers` | OAuth 2.0 server controllers + member API endpoints. |
| `Composing` | `MemberAuthComposer` — DI registration, OpenIddict server extension, external cookie scheme, OAuth client seeding on app startup. |
| `Internal` | `MemberAuthProviderRegistry` (runtime lookup) and `MemberAuthProviderRegistrar` (shared scaffold consumed by per-provider extensions). |
| `Providers/{Name}/` | One folder per provider with a small extension class (`AddXxxMemberAuth`) called from `Program.cs`. |
| `Views` | RCL views resolved by MVC view conventions. |

## Related Projects

- `Ph.ContentApi` consumes `IContentApiMemberAccessService` to gate protected content.
- `Ph.ContentApi.Contracts` provides `ApiControllerBase`, route attributes, and the `[ApiAccess]` filter.
- `Ph.BasePackage` provides `ContentApiConfig`, `IConfiguration` extensions, and shared helpers.

## Adding New Endpoints

- Place the controller under `Controllers/`. Inherit from `ApiControllerBase` (`Ph.ContentApi.Contracts.Controllers`).
- Decorate with `[ApiVersion]`, `[VersionedContentApiRoute(...)]`, `[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Member)]`.
- Public endpoints (no API key, no member auth) need `[AllowAnonymous]` so the `[ApiAccess]` filter skips the API-key check.
- Member-gated endpoints should specify the OpenIddict validation scheme explicitly: `[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]`.

## Adding New OIDC Providers

Mirrors the `Ph.Auth` SSO pattern: each provider has a small extension file under `Providers/{Name}/` that calls the shared `MemberAuthProviderRegistrar.RegisterOidcProvider(...)`.

1. Create `Providers/Google/GoogleMemberAuthExtensions.cs`:

   ```csharp
   public static class GoogleMemberAuthExtensions
   {
       public const string SchemeName = "Google";
       public const string ConfigSectionKey = "Google";

       public static IUmbracoBuilder AddGoogleMemberAuth(this IUmbracoBuilder builder, IConfiguration configuration)
           => MemberAuthProviderRegistrar.RegisterOidcProvider(
               builder, configuration, SchemeName, ConfigSectionKey);
   }
   ```

2. Add the config section to `appsettings.Local.json`:

   ```json
   "PhCreative": {
     "MemberAuth": {
       "Google": {
         "Enabled": true,
         "DisplayName": "Sign in with Google",
         "Authority": "https://accounts.google.com",
         "ClientId": "<client-id>",
         "ClientSecret": "<client-secret>"
       }
     }
   }
   ```

3. Wire it up in `Program.cs`:

   ```csharp
   umbBuilder.AddGoogleMemberAuth(builder.Configuration);
   ```

4. Register the callback URL `https://<host>/umbraco/hd/auth/signin-google-member` (lower-cased scheme name) in the IdP admin console. Override via the `CallbackPath` setting if the IdP requires a different path.

For provider-specific quirks (e.g. Entra ID's `AdditionalValidIssuers`, Okta-style remote-auth hardening) pass a `configureOptions` delegate as the last argument to `RegisterOidcProvider` — see `MicrosoftMemberAuthExtensions` for an example.

Non-OIDC providers (e.g. GitHub, which is OAuth2 only with no `/.well-known/openid-configuration`) cannot use `RegisterOidcProvider`. Add a separate extension that calls `services.AddAuthentication().AddOAuth(...)` directly and contributes an `IMemberAuthProviderRegistration` singleton so the controller + view pick it up.
