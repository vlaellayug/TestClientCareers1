# HD Content API - Member Authentication

OAuth 2.0 Authorization Code Flow + PKCE authentication for member-protected content.

## Table of Contents

- [Overview](#overview)
- [OAuth 2.0 Flow](#oauth-20-flow)
- [Configuration](#configuration)
- [API Endpoints](#api-endpoints)
- [Frontend Integration](#frontend-integration)
- [External Identity Providers](#external-identity-providers)
- [Protected Content Access](#protected-content-access)
- [Security Considerations](#security-considerations)
- [Troubleshooting](#troubleshooting)

---

## Overview

The Member Authentication system provides standards-compliant OAuth 2.0 + PKCE authentication for Umbraco members, enabling protected content access via Umbraco's Public Access feature.

### Key Features

- **OAuth 2.0 Authorization Code Flow + PKCE** - Standards-compliant, secure authentication
- **Refresh Tokens** - 14-day expiry with automatic rotation for silent token renewal
- **Token Revocation** - Instant logout via database-backed reference tokens
- **SSO Integration** - Microsoft Entra ID and Okta support
- **Auto-Provisioning** - Automatic member creation from external IdPs
- **Group Sync** - Map IdP groups to Umbraco member groups

### Architecture

```
┌─────────────────┐     ┌──────────────────────────────────────────────────┐
│  Frontend App   │     │              HD Content API                      │
│  (React, Next)  │     │                                                  │
├─────────────────┤     │  ┌─────────────────────────────────────────┐    │
│                 │────▶│  │ OAuth2AuthorizeController               │    │
│ OAuth 2.0 +     │     │  │ OAuth2TokenController                   │    │
│ PKCE Flow       │     │  │ OAuth2RevocationController              │    │
│                 │     │  │ OAuth2LoginController                   │    │
│                 │     │  └────────┬────────────────────────────────┘    │
└─────────────────┘     │           │                                     │
                        │  ┌────────▼──────────────────────────────┐      │
                        │  │     OpenIddict 4.x (OAuth Server)     │      │
                        │  └────────┬──────────────────────────────┘      │
                        │           │                                     │
                        │  ┌────────▼─────────────────┬──────────────┐    │
                        │  │ OidcTokenValidator       │ Member       │    │
                        │  │ (Microsoft/Okta)         │ Provisioning │    │
                        │  └──────────────────────────┴──────────────┘    │
                        │                                                  │
                        │  ┌──────────────────────────────────────────┐   │
                        │  │  ContentApiMemberAccessService           │   │
                        │  │  (checks IPublicAccessService)           │   │
                        │  └──────────────────────────────────────────┘   │
                        └──────────────────────────────────────────────────┘
```

---

## OAuth 2.0 Flow

### Endpoints

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/umbraco/hd/api/v1/oauth2/authorize` | GET | Authorization endpoint (redirect user here) |
| `/umbraco/hd/api/v1/oauth2/token` | POST | Token endpoint (exchange code, refresh tokens) |
| `/umbraco/hd/api/v1/oauth2/revoke` | POST | Revocation endpoint (logout) |
| `/umbraco/hd/api/v1/oauth2/login` | GET | Login page (username/password + SSO) |

### Flow Diagram

```
┌──────────┐                                      ┌──────────┐
│  Client  │                                      │ Umbraco  │
│   App    │                                      │   CMS    │
└────┬─────┘                                      └────┬─────┘
     │                                                 │
     │ 1. Generate PKCE code_verifier                 │
     │    code_challenge = SHA256(code_verifier)      │
     │                                                 │
     │ 2. GET /oauth2/authorize?                      │
     │    client_id=umbraco-member                    │
     │    &redirect_uri=https://app.com/callback      │
     │    &response_type=code                         │
     │    &code_challenge={challenge}                 │
     │    &code_challenge_method=S256                 │
     │    &scope=openid offline_access                │
     ├────────────────────────────────────────────────>│
     │                                                 │
     │ 3. Not authenticated → redirect to login       │
     │<────────────────────────────────────────────────┤
     │    /oauth2/login?returnUrl=/oauth2/authorize   │
     │                                                 │
     │ 4. User authenticates (form or SSO)            │
     │    ─ Username/password login                   │
     │    ─ Microsoft Entra ID SSO                    │
     │    ─ Okta SSO                                  │
     │                                                 │
     │ 5. Redirect: callback?code=abc123              │
     │<────────────────────────────────────────────────┤
     │                                                 │
     │ 6. POST /oauth2/token                          │
     │    grant_type=authorization_code               │
     │    code=abc123                                 │
     │    code_verifier={verifier}                    │
     │    redirect_uri=https://app.com/callback       │
     ├────────────────────────────────────────────────>│
     │                                                 │
     │ 7. Response:                                   │
     │    {                                           │
     │      "access_token": "at_xyz...",              │
     │      "refresh_token": "rt_abc...",             │
     │      "token_type": "Bearer",                   │
     │      "expires_in": 3600,                       │
     │      "scope": "openid offline_access"          │
     │    }                                           │
     │<────────────────────────────────────────────────┤
     │                                                 │
     │ 8. Use access_token in API calls               │
     │                                                 │
     │ 9. When expires, refresh:                      │
     │    POST /oauth2/token                          │
     │    grant_type=refresh_token                    │
     │    refresh_token=rt_abc...                     │
     ├────────────────────────────────────────────────>│
     │                                                 │
     │ 10. New tokens (rotated refresh_token)         │
     │<────────────────────────────────────────────────┤
```

---

## Configuration

Add to `appsettings.json`:

```json
{
  "PhCreative": {
    "MemberAuth": {
      "Enabled": true,
      "RequireAuthForProtectedContent": true,

      "OAuth2": {
        "Enabled": true,
        "AllowedRedirectUris": [
          "https://www.mysite.com/auth/callback",
          "https://uat.mysite.com/auth/callback",
          "http://localhost:3000/auth/callback"
        ],
        "AccessTokenLifetimeMinutes": 60,
        "RefreshTokenLifetimeDays": 14,
        "EnableTokenRotation": true,
        "AuthorizationCodeLifetimeMinutes": 10
      },

      "DefaultMemberType": "Member",
      "DefaultMemberGroup": "Website Members",

      "Microsoft": {
        "Enabled": true,
        "DisplayName": "Sign in with Microsoft",
        "Authority": "https://login.microsoftonline.com/{tenant-id}/v2.0",
        "ClientId": "{client-id}",
        "ClientSecret": "{client-secret}",
        "AdditionalValidIssuers": [
          "https://sts.windows.net/{tenant-id}/"
        ],
        "GroupMappings": {
          "{azure-group-object-id}": "Premium Members"
        }
      },

      "Okta": {
        "Enabled": false,
        "DisplayName": "Sign in with Okta",
        "Authority": "https://your-domain.okta.com/oauth2/default",
        "ClientId": "{client-id}",
        "ClientSecret": "{client-secret}",
        "GroupMappings": {
          "okta-group-name": "Premium Members"
        }
      }
    }
  }
}
```


### Configuration Options

#### OAuth2Settings

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `Enabled` | bool | `true` | Enable OAuth 2.0 authorization server |
| `AllowedRedirectUris` | string[] | `[]` | Whitelist of allowed redirect URIs (must be absolute) |
| `AccessTokenLifetimeMinutes` | int | `60` | Access token lifetime (1-1440 minutes) |
| `RefreshTokenLifetimeDays` | int | `14` | Refresh token lifetime (1-90 days) |
| `EnableTokenRotation` | bool | `true` | One-time use refresh tokens (recommended) |
| `AuthorizationCodeLifetimeMinutes` | int | `10` | Authorization code lifetime (1-10 minutes) |

#### OIDC Provider Settings (entries under `Providers`)

The dictionary key (e.g. `"Microsoft"`, `"Okta"`, `"Google"`) is the ASP.NET Core authentication scheme name **and** the route token (lower-cased) used for `/oauth2/login/{key}` and `/oauth2/callback/{key}`.

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `Enabled` | bool | `false` | Enable this OIDC provider |
| `DisplayName` | string | `Sign in with {key}` | Label rendered on the login button |
| `Authority` | string | - | OIDC authority URL |
| `ClientId` | string | - | Application/Client ID from IdP |
| `ClientSecret` | string | - | Client secret for confidential flows |
| `CallbackPath` | string | `/umbraco/hd/auth/signin-{key}-member` | OIDC handler callback path (must match the IdP redirect URI) |
| `AdditionalValidIssuers` | string[] | `[]` | Additional valid token issuers (Microsoft v1/v2 compatibility) |
| `GroupMappings` | Dictionary | `{}` | Map IdP group IDs/names to Umbraco member groups |

---

## API Endpoints

### OAuth 2.0 Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/oauth2/authorize` | Authorization endpoint (redirects to login if needed) |
| POST | `/oauth2/token` | Token endpoint (supports `authorization_code` and `refresh_token` grants) |
| POST | `/oauth2/revoke` | Revoke access or refresh token |
| GET | `/oauth2/login` | Display login page |
| POST | `/oauth2/login` | Handle username/password login |
| GET | `/oauth2/login/{provider}` | Initiate external OIDC login for the named provider (key from `Providers`, case-insensitive) |
| GET | `/oauth2/callback/{provider}` | External OIDC callback for the named provider |

### Response Codes

| Code | Meaning |
|------|---------|
| 200 | Success |
| 400 | Bad request (invalid input, feature disabled) |
| 401 | Authentication failed or required |
| 403 | Access denied (authenticated but not authorized) |

---

## Frontend Integration

Minimal starter for a Next.js frontend using [Better Auth](https://www.better-auth.com/) with the Content API as a generic OAuth 2.0 provider. Better Auth handles PKCE, the callback exchange, and token refresh server-side; the browser only sees Better Auth's session cookie.

Verified against: Next.js 16.2.4, React 19, better-auth 1.6.11.

### 1. Install

```bash
npm install better-auth
```

### 2. Backend config

Add the frontend's callback URL to `PhCreative:MemberAuth:OAuth2:AllowedRedirectUris`. The path is `/api/auth/oauth2/callback/{providerId}`, where `{providerId}` matches the value you pick in step 4:

```
http://localhost:3000/api/auth/oauth2/callback/umbraco
```

### 3. Environment variables (`.env.local`)

```
BETTER_AUTH_SECRET=<random 32+ char string>
BETTER_AUTH_URL=http://localhost:3000
NEXT_PUBLIC_BETTER_AUTH_URL=http://localhost:3000
CONTENT_DELIVERY_URL=http://localhost:5000/umbraco/hd/api/v1

# Dev-only: accept the localhost self-signed cert during the server-side
# token exchange. Drop this in production where the backend uses a real cert.
NODE_TLS_REJECT_UNAUTHORIZED=0
```

### 4. Server: `lib/auth.ts`

```ts
import { betterAuth } from "better-auth";
import { memoryAdapter } from "better-auth/adapters/memory";
import { genericOAuth } from "better-auth/plugins";

const BACKEND = process.env.CONTENT_DELIVERY_URL!;

// Decode the id_token payload to surface basic claims. The token round-trips
// through our own backend, so we trust it without verifying the signature
// here. For a production app, verify against the JWKS endpoint.
function decodeIdToken(jwt: string) {
  const payload = jwt.split(".")[1];
  if (!payload) return null;
  return JSON.parse(Buffer.from(payload, "base64url").toString("utf-8")) as {
    sub: string;
    email?: string;
    name?: string;
  };
}

export const auth = betterAuth({
  secret: process.env.BETTER_AUTH_SECRET!,
  baseURL: process.env.BETTER_AUTH_URL!,
  // Memory adapter: cookie-only sessions, nothing persisted. Swap in a real
  // adapter (Prisma, Drizzle, etc.) before going to production.
  database: memoryAdapter({ user: [], session: [], account: [], verification: [] }),
  plugins: [
    genericOAuth({
      config: [
        {
          providerId: "umbraco",
          clientId: "umbraco-member",
          clientSecret: "", // PKCE public client -- no secret
          authorizationUrl: `${BACKEND}/oauth2/authorize`,
          tokenUrl: `${BACKEND}/oauth2/token`,
          scopes: ["openid", "offline_access"],
          pkce: true,
          getUserInfo: async (tokens) => {
            const claims = decodeIdToken(tokens.idToken ?? "");
            if (!claims) throw new Error("Missing id_token");
            return {
              id: claims.sub,
              email: claims.email ?? "",
              name: claims.name ?? "",
              emailVerified: true,
            };
          },
        },
      ],
    }),
  ],
});
```

### 5. Mount the handler: `app/api/auth/[...all]/route.ts`

```ts
import { auth } from "@/lib/auth";
import { toNextJsHandler } from "better-auth/next-js";

// Required on Next 16 + Turbopack. Without `dynamic = "force-dynamic"` the dev
// server tries to statically pre-render the catch-all auth route on first hit
// and crashes the Turbopack worker, leaving every subsequent /api/auth/* request
// stuck at 500. `runtime = "nodejs"` keeps Buffer / crypto available for the
// id_token decode below.
export const dynamic = "force-dynamic";
export const runtime = "nodejs";

export const { GET, POST } = toNextJsHandler(auth);
```

### 6. Client: `lib/auth-client.ts`

```ts
import { createAuthClient } from "better-auth/react";
import { genericOAuthClient } from "better-auth/client/plugins";

export const authClient = createAuthClient({
  baseURL: process.env.NEXT_PUBLIC_BETTER_AUTH_URL ?? "/",
  plugins: [genericOAuthClient()],
});
```

### 7. Sign in / out / read session

```tsx
"use client";
import { authClient } from "@/lib/auth-client";

export function AuthDemo() {
  const { data: session, isPending } = authClient.useSession();
  if (isPending) return <p>Loading...</p>;

  if (!session) {
    return (
      <button
        onClick={() =>
          authClient.signIn.oauth2({ providerId: "umbraco", callbackURL: "/" })
        }
      >
        Sign in
      </button>
    );
  }

  return (
    <>
      <p>Hello {session.user.name}</p>
      <button onClick={() => authClient.signOut()}>Sign out</button>
    </>
  );
}
```

### Next steps (out of scope for this starter)

- **Calling protected Content API endpoints:** the Umbraco access_token is stored in Better Auth's account record, not in the session cookie. Add a Next.js route handler that reads the account via `auth.api.*` and proxies requests to the Content API with a `Bearer` header.
- **Revoke on sign-out:** call `${BACKEND}/oauth2/revoke` from a Better Auth `before` hook on `/sign-out` to kill the refresh_token server-side.
- **Real session store:** swap `memoryAdapter` for Prisma / Drizzle / Postgres for production.

A working reference implementation that does all of the above lives in [`apps/frontend/src/lib/auth.ts`](https://github.com/HappydanceDev/Base) in the `Base` repo.

---

## External Identity Providers

### Microsoft Entra ID Configuration

#### Azure Portal Setup

**1. Register application**
- Go to [Azure Portal](https://portal.azure.com)
- Navigate to **Microsoft Entra ID** → **App registrations**
- Click **New registration**
- Name: "My Website - Member Auth"
- Supported account types: Single tenant (recommended)
- Click **Register**

**2. Configure Authentication**
- Go to **Authentication**
- Click **Add a platform** → **Web**
- Redirect URI: `https://your-umbraco-site.com/umbraco/hd/api/v1/oauth2/callback/microsoft`
- Check ✓ **ID tokens**
- Click **Save**

**3. Configure Token Claims**
- Go to **Token configuration**
- Add optional claims:
  - ✓ `email` (required)
  - ✓ `given_name`
  - ✓ `family_name`

**4. Configure Groups (optional)**
- In **Token configuration** → **Add groups claim**
- Select **Security groups**
- For ID token, select **Group ID**

**5. Create Client Secret**
- Go to **Certificates & secrets**
- Click **New client secret**
- Copy the secret value immediately

**6. Gather Configuration**
- From **Overview**: Copy **Application (client) ID** and **Directory (tenant) ID**
- Get group Object IDs from **Microsoft Entra ID** → **Groups**

#### Umbraco Configuration

```json
{
  "Microsoft": {
    "Enabled": true,
    "Authority": "https://login.microsoftonline.com/{tenant-id}/v2.0",
    "ClientId": "{application-client-id}",
    "ClientSecret": "{client-secret}",
    "AdditionalValidIssuers": [
      "https://sts.windows.net/{tenant-id}/"
    ],
    "GroupMappings": {
      "{entra-group-object-id}": "Premium Members"
    }
  }
}
```

### Okta Configuration

#### Okta Admin Console Setup

**1. Create OIDC application**
- Log in to [Okta Admin Console](https://your-domain-admin.okta.com)
- Navigate to **Applications** → **Applications**
- Click **Create App Integration**
- Sign-in method: **OIDC - OpenID Connect**
- Application type: **Web Application**
- Click **Next**

**2. Configure application**
- App integration name: "My Website - Member Auth"
- Grant types:
  - ✓ **Authorization Code**
  - ✓ **Refresh Token**
- Sign-in redirect URI: `https://your-umbraco-site.com/umbraco/hd/api/v1/oauth2/callback/okta`
- Controlled access: **Allow everyone in your organization to access**
- Click **Save**

**3. Configure Authorization Server**
- Go to **Security** → **API** → **Authorization Servers**
- Click **default**
- Go to **Claims** tab
- Add groups claim (if using group mapping):
  - Name: `groups`
  - Include in: **ID Token**, **Always**
  - Value type: **Groups**
  - Filter: **Matches regex** `.*`

**4. Create Access Policy**
- In **Access Policies** tab → **Add Policy**
- Create rule:
  - Grant type: ✓ **Authorization Code**
  - User is: **Any user assigned the app**
  - Scopes: `openid`, `profile`, `email`, `groups`

**5. Gather Configuration**
- Copy **Client ID** and **Client secret**
- Note the **Issuer** URL: `https://your-domain.okta.com/oauth2/default`

**6. Assign Users**
- Go to **Assignments** tab
- Assign users/groups who can authenticate

#### Umbraco Configuration

```json
{
  "Okta": {
    "Enabled": true,
    "Authority": "https://your-domain.okta.com/oauth2/default",
    "ClientId": "{client-id}",
    "ClientSecret": "{client-secret}",
    "GroupMappings": {
      "Premium Members": "Premium Members",
      "VIP Members": "VIP Members"
    }
  }
}
```

### Group Mapping

Map external IdP groups to Umbraco member groups:

- **Microsoft Entra ID**: Use group **Object IDs** (GUIDs) as keys
- **Okta**: Use group **names** as keys

Groups are synced each time a member authenticates via SSO.

### Auto-Provisioning

When a user authenticates via external IdP and doesn't exist in Umbraco:

1. New member created with `DefaultMemberType`
2. Email and name populated from IdP claims
3. `externalProvider` and `externalSubject` properties set (if they exist)
4. Member assigned to `DefaultMemberGroup` (if configured)
5. IdP groups mapped to Umbraco groups

---

## Protected Content Access

### How It Works

1. Content editors protect pages using Umbraco's **Public Access** feature
2. They assign access to specific members or member groups
3. The API checks these rules when content is requested
4. Unauthenticated requests receive 401, unauthorized requests receive 403

### PublicAccessStatus Values

| Status | HTTP Code | Description |
|--------|-----------|-------------|
| `AccessAccepted` | 200 | Member has access |
| `NotLoggedIn` | 401 | No authentication provided |
| `NotApproved` | 403 | Member account not approved |
| `LockedOut` | 403 | Member account locked |
| `AccessDenied` | 403 | Member not in allowed group |

---

## Security Considerations

### OAuth 2.0 Security

- **PKCE Required**: Prevents authorization code interception attacks
- **Reference Tokens**: Database-backed tokens enable instant revocation
- **Token Rotation**: One-time use refresh tokens reduce theft impact
- **Short Lifetimes**: Access tokens expire after 60 minutes (configurable)

### Token Storage

- **Access Tokens**: Store in memory or sessionStorage (cleared on tab close)
- **Refresh Tokens**: Store in secure HTTP-only cookies or localStorage
- **Never** expose tokens in URLs or logs

### Return URL Validation

- All redirect URIs validated against `AllowedRedirectUris` whitelist
- Prevents open redirect vulnerabilities
- Must be absolute URIs with scheme

### CSRF Protection

- Login form uses `[ValidateAntiForgeryToken]`
- State parameter used in OAuth flow
- PKCE provides additional protection

### Account Security

- Account lockout after failed attempts (Umbraco default)
- Locked/unapproved members cannot authenticate
- External IdP users are auto-approved (pre-verified by IdP)

---

## Troubleshooting

### Common Issues

**"OAuth 2.0 is not enabled" error**
- Check that `MemberAuth.Enabled` and `OAuth2.Enabled` are both `true`

**"Invalid redirect_uri" error**
- Add your frontend callback URL to `AllowedRedirectUris`
- Must be absolute URI: `https://example.com/callback` or `http://localhost:3000/callback`

**"Member must be authenticated" challenge**
- User not logged in - they'll be redirected to `/oauth2/login`
- After login, they'll be redirected back to complete the authorization

**Microsoft Entra ID "Invalid issuer" error**
- Add v1 issuer to `AdditionalValidIssuers`: `https://sts.windows.net/{tenant-id}/`

**Member not provisioned after SSO**
- Verify `DefaultMemberType` exists in Umbraco
- Check that email claim is present in IdP token
- Review logs for provisioning errors

**Protected content returns 401**
- Verify access token is sent in `Authorization: Bearer {token}` header
- Check token hasn't expired
- Verify member exists and is approved in Umbraco

**Login page returns 404**
- Ensure `Views/ContentApi/Login.cshtml` exists in `Ph.Umbraco.Web`

### Logging

Enable detailed logging in `appsettings.Development.json`:

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Override": {
        "Ph.ContentApi.Auth.Services": "Debug",
        "Ph.ContentApi.Auth.Controllers": "Debug"
      }
    }
  }
}
```

### Testing Without Auth

Bypass auth checks during development:

```json
{
  "MemberAuth": {
    "Enabled": true,
    "RequireAuthForProtectedContent": false
  }
}
```

---

## Service Reference

### IContentApiAuthService

Main authentication service.

```csharp
public interface IContentApiAuthService
{
    Task<MemberIdentityUser?> GetCurrentMemberAsync();
}
```

### IContentApiMemberAccessService

Checks member access to protected content.

```csharp
public interface IContentApiMemberAccessService
{
    bool IsEnabled { get; }
    Task<PublicAccessStatus> MemberHasAccessToAsync(IPublishedContent content);
    Task<List<IPublishedContent>> FilterAccessibleContentAsync(IEnumerable<IPublishedContent> contents);
}
```

### IOidcTokenValidator

Validates tokens from external identity providers.

```csharp
public interface IOidcTokenValidator
{
    Task<OidcValidationResult> ValidateTokenAsync(string provider, string token);
}
```

### IMemberProvisioningService

Creates and updates members from external IdP data.

```csharp
public interface IMemberProvisioningService
{
    Task<MemberIdentityUser> FindOrCreateMemberAsync(OidcValidationResult oidcResult, string provider);
}
```

---

## File Structure

All auth code lives in the `Ph.ContentApi.Auth` project (Razor Class Library).

```
Ph.ContentApi.Auth/
├── README.md                                # This documentation
├── AGENTS.md / CLAUDE.md                    # Project-level guidance
├── Configuration/
│   ├── MemberAuthSettings.cs                # Root settings (bound to PhCreative:MemberAuth)
│   ├── OAuth2Settings.cs                    # OAuth 2.0 server settings
│   └── OidcProviderSettings.cs              # Per-provider IdP settings
├── Services/
│   ├── IContentApiAuthService.cs            # Current-member resolution interface
│   ├── ContentApiAuthService.cs             # Current-member resolution implementation
│   ├── IContentApiMemberAccessService.cs    # Public-access check interface
│   ├── ContentApiMemberAccessService.cs     # Public-access check implementation
│   ├── IOidcTokenValidator.cs               # OIDC validation interface (+ OidcValidationResult record)
│   ├── OidcTokenValidator.cs                # OIDC validation implementation
│   ├── IMemberProvisioningService.cs        # Member provisioning interface
│   └── MemberProvisioningService.cs         # Member provisioning implementation
├── Controllers/
│   ├── OAuth2Routes.cs                      # Endpoint path constants + helpers
│   ├── OAuth2AuthorizeController.cs         # Authorization endpoint
│   ├── OAuth2TokenController.cs             # Token endpoint
│   ├── OAuth2RevocationController.cs        # Revocation endpoint
│   └── OAuth2LoginController.cs             # Login page + generic external SSO dispatch + LoginPageModel
├── Composing/
│   └── MemberAuthComposer.cs                # DI registration + OpenIddict server extension + external cookie scheme + SeedOAuthClientHandler
├── Internal/
│   ├── MemberAuthProviderRegistry.cs        # Runtime lookup for registered external providers
│   └── MemberAuthProviderRegistrar.cs       # Shared scaffold consumed by per-provider Add*MemberAuth extensions
├── Providers/
│   ├── Microsoft/
│   │   └── MicrosoftMemberAuthExtensions.cs # AddMicrosoftMemberAuth (reads PhCreative:MemberAuth:Microsoft)
│   └── Okta/
│       └── OktaMemberAuthExtensions.cs      # AddOktaMemberAuth (reads PhCreative:MemberAuth:Okta)
└── Views/
    ├── _ViewImports.cshtml                  # @using Ph.ContentApi.Auth.Controllers
    └── OAuth2Login/
        └── Login.cshtml                     # Login form (resolved by controller-name convention)
```
