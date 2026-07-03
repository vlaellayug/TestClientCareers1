# Ph.Auth

Authentication and Single Sign-On (SSO) for Umbraco 13 **back office** (editors).

A single shared scaffold drives every provider so the per-provider code is tiny: one `IdP-specific AddXxx` call and (optionally) a custom auto-link or sign-in gate. Adding a new IdP is a ~20-line file.

Member (front-end visitor) authentication lives in [`Ph.ContentApi.Auth`](../Ph.ContentApi.Auth) and runs over OAuth 2.0 + PKCE, not Umbraco's `MemberExternalLoginProviderOptions` pipeline. Ph.Auth's job stops at the back office.

## What's in the box

| Folder | Purpose |
|--------|---------|
| `Configuration/` | `SsoProviderOptions` (per-provider), `PhCreativeAuthOptions` (`PhCreative` root section), `SsoConfigurationKeys` (config section keys), `SsoAudience`. All internal. |
| `Internal/` | `SsoRegistrar` (shared DI/scheme registration), `BackOfficeSsoProviderOptionsConfigurator`. All internal. |
| `Providers/Okta/` | Okta back-office extension (`AspNet.Security.OAuth.Okta`). |
| `Providers/Microsoft/` | Client-facing Microsoft Account OAuth back-office extension. |
| `Providers/JumpCloud/` | JumpCloud back-office extension (uses the hand-rolled OAuth handler in `JumpCloud/`). |
| `Providers/PhCreative/` | Internal Happydance / Ph.Creative Entra ID via `Microsoft.Identity.Web`. Custom claim mapping (`Assigned Roles` → groups; `Display Name` → user name) and internal-domain sign-in gate. |
| `JumpCloud/` | The custom JumpCloud OAuth2 handler (`JumpCloudAuthenticationHandler` / `Defaults` / `Options` / `Extensions`). Mirrors the public surface of an `AspNet.Security.OAuth.*` package. |
| `Notifications/DisablePasswordResetEmailNotification.cs` | Cancels the default password-reset email for users on a `SsoEmailDomains` address and replies with a "use SSO" message instead. Auto-registered. |

## Packages consumed

- [Microsoft.AspNetCore.Authentication.MicrosoftAccount](https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.MicrosoftAccount)
- [Microsoft.Identity.Web](https://www.nuget.org/packages/Microsoft.Identity.Web)
- [AspNet.Security.OAuth.Okta](https://www.nuget.org/packages/AspNet.Security.OAuth.Okta/)
- JumpCloud is implemented in-project on top of `Microsoft.AspNetCore.Authentication.OAuth`.

## Wiring it up

From [`Ph.Umbraco.Web/Program.cs`](../Ph.Umbraco.Web/Program.cs), after `AddComposers()` and before `Build()`:

```csharp
// Back-office providers (pick one — they share the back-office login screen):
umbBuilder.AddPhCreativeBackOfficeSso(builder.Configuration); // internal Happydance staff
// umbBuilder.AddMicrosoftBackOfficeSso(builder.Configuration);
// umbBuilder.AddOktaBackOfficeSso(builder.Configuration);
// umbBuilder.AddJumpCloudBackOfficeSso(builder.Configuration);
```

## Configuration

Every provider section binds to `SsoProviderOptions`. New optional properties default to today's behaviour, so existing config keeps working.

### Common `SsoProviderOptions` properties

| Property | Default | Description |
|----------|---------|-------------|
| `DisplayName` | `"SSO"` | Label on the login button. |
| `DenyLocalLogin` | `false` | Hides the username/password form. Leave `false` until SSO is verified — otherwise a broken IdP locks everyone out. |
| `DefaultCulture` | `"en-US"` | Culture assigned to auto-linked accounts on first sign-in. |
| `DefaultUserGroups` | `["editor"]` | Umbraco user-group aliases for auto-linked editors. Ignored by `PhCreative` (derives groups from the `RolesClaimType` claim instead). |
| `AllowedEmailDomains` | `[]` | If non-empty, sign-in is rejected unless the principal's email ends with one of these (e.g. `"@acme.com"`). Useful for restricting back-office access. |
| `AutoLinkExternalAccount` | `true` | Auto-create the local user on first external sign-in. |
| `AllowManualLinking` | `false` | Allow a signed-in user to manually attach an external account. |
| `ButtonColor` / `ButtonLook` / `Icon` | Umbraco defaults | Login-button styling. |

### `ClientSSO:Okta`

```json
"ClientSSO": {
  "Okta": {
    "DisplayName": "Okta",
    "DenyLocalLogin": false,
    "DefaultCulture": "en-GB",
    "DefaultUserGroups": [ "editor" ],
    "Credentials": {
      "ClientId": "",
      "ClientSecret": "",
      "CallbackPath": "/umbraco-signin-okta/",
      "Domain": "https://your-tenant.okta.com"
    }
  }
}
```

`Credentials` binds to `OktaAuthenticationOptions`. `Domain` is the Okta org URL.

### `ClientSSO:Microsoft`

```json
"ClientSSO": {
  "Microsoft": {
    "DisplayName": "Microsoft",
    "DenyLocalLogin": false,
    "DefaultCulture": "en-GB",
    "DefaultUserGroups": [ "editor" ],
    "Credentials": {
      "ClientId": "",
      "ClientSecret": "",
      "CallbackPath": "/umbraco-signin-microsoft/",
      "AuthorizationEndpoint": "https://login.microsoftonline.com/TENANTID/oauth2/v2.0/authorize",
      "TokenEndpoint": "https://login.microsoftonline.com/TENANTID/oauth2/v2.0/token"
    }
  }
}
```

Replace `TENANTID` with the Azure AD tenant GUID. Use this for **single-tenant** client Azure tenants — for richer claim handling and multi-tenant, prefer the PhCreative variant.

### `ClientSSO:JumpCloud`

```json
"ClientSSO": {
  "JumpCloud": {
    "DisplayName": "JumpCloud",
    "DefaultUserGroups": [ "editor" ],
    "Credentials": {
      "ClientId": "",
      "ClientSecret": "",
      "CallbackPath": "/umbraco-signin-jumpcloud/",
      "Domain": "https://oauth.id.jumpcloud.com"
    }
  }
}
```

`Domain` defaults to `https://oauth.id.jumpcloud.com` and is used to build the authorize/token/userinfo endpoints.

### `PhCreative:AzureSSO` (internal staff)

```json
"PhCreative": {
  "AzureSSO": {
    "DisplayName": "Happydance",
    "DenyLocalLogin": false,
    "Credentials": {
      "Instance": "https://login.microsoftonline.com/",
      "TenantId": "<tenant-guid>",
      "ClientId": "<app-registration-client-id>",
      "ClientSecret": "<app-registration-secret>",
      "CallbackPath": "/umbraco-signin-microsoft-ph/",
      "SignedOutCallbackPath": "/umbraco-signin-microsoft-ph/"
    }
  },
  "SsoEmailDomains": [ "@ph-creative.com", "@happydance.love" ],
  "RolesClaimType": "Assigned Roles",
  "DisplayNameClaimType": "Display Name"
}
```

Notes:

- Credential values can be `<db>` and pulled from `Ph.ConfigProviders` (encrypted DB-backed config). The existing keys in `Ph.ConfigProviders` (`PhCreative:AzureSSO:Credentials:ClientId`, `:ClientSecret`, `:TenantId`) are unchanged.
- `PhCreative:SsoEmailDomains`, `:RolesClaimType` and `:DisplayNameClaimType` are optional — they default to the previously hardcoded values (`@ph-creative.com`, `@happydance.love`, `Assigned Roles`, `Display Name`) when omitted. Override them per-environment if you need to add an internal domain or accommodate a different IdP claim shape.
- Sign-in is rejected for any email that does not end with one of `SsoEmailDomains`.
- Umbraco user groups are derived from the `RolesClaimType` claim — make sure the Entra ID app registration exposes app roles whose values match Umbraco user-group aliases.
- A `DisplayNameClaimType` claim, if present, becomes the Umbraco user's display name; otherwise the principal identity name is used.

## Password reset behaviour

`DisablePasswordResetEmailNotification` listens for `SendEmailNotification` events. When a `PasswordReset` email is about to be sent to an address ending with one of `PhCreative:SsoEmailDomains`, it:

1. Calls `notification.HandleEmail()` to suppress the default reset email.
2. Sends a replacement email explaining the user must reset their password in their Microsoft account.
3. Logs a warning containing the requesting email address.

Registered automatically by `DisablePasswordResetEmailComposer` — no wiring required.

## Adding a new SSO provider

The shared scaffold removes ~95% of the boilerplate. A new provider is one file:

```csharp
public static class FoobarSsoExtensions
{
    internal const string BackOfficeSchemeName = "FoobarUsers";

    public static IUmbracoBuilder AddFoobarBackOfficeSso(this IUmbracoBuilder builder, IConfiguration configuration)
    {
        return SsoRegistrar.RegisterBackOfficeProvider(
            builder, configuration, BackOfficeSchemeName,
            configSectionKey: "ClientSSO:Foobar",
            configureScheme: (authBuilder, scheme, displayName, config) =>
            {
                authBuilder.AddFoobar(scheme, displayName, options =>
                    config.GetSection("ClientSSO:Foobar:Credentials").Bind(options));
            });
    }
}
```

Custom claim mapping or sign-in gates? Pass `onAutoLinking` / `onExternalLogin` to `SsoRegistrar.RegisterBackOfficeProvider` — see `PhCreativeSsoExtensions` for the most involved example.

Then add the new section key to `SsoConfigurationKeys` (or pass it inline as above) and the per-environment config block to `appsettings.json`.

## IdP setup checklist

1. Register an application in the IdP and obtain `ClientId` / `ClientSecret`.
2. Set the redirect URI on the IdP side to `https://<your-host>{CallbackPath}` — must match the configured `CallbackPath` exactly (trailing slash included).
3. Populate `appsettings.Local.json` (dev) or environment/config-provider entries (staging/prod). **Never commit real secrets.**
4. Call the appropriate `Add*BackOfficeSso` extension in `Program.cs`.
5. Deploy with `DenyLocalLogin: false`, verify SSO works end-to-end, then flip to `true` to enforce SSO-only sign-in.
6. Confirm `DefaultUserGroups` aliases exist in Umbraco — invalid aliases will silently leave new accounts with no permissions.

## Further reading

- Internal: [SSO Single Sign-On (Confluence)](https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/100302849/SSO+Single+Sign-On)
- Umbraco: [Back-office external login providers](https://docs.umbraco.com/umbraco-cms/reference/security/external-login-providers)
- Microsoft: [Microsoft.Identity.Web](https://learn.microsoft.com/en-us/entra/msal/dotnet/microsoft-identity-web/)
