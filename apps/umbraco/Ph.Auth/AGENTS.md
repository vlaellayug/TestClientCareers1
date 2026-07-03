# Ph.Auth — agent notes

See [README.md](README.md) for the full project overview, config shape, and how to add a provider. This file lists non-obvious things to know before editing.

## Load-bearing details — don't "tidy" these

- **`IConfigureOptions<T>` + `IConfigureNamedOptions<T>` are registered twice on purpose** in `Internal/SsoRegistrar.cs`. Collapsing to just the named registration silently breaks sign-in: Umbraco's `OptionsFactory` resolves `IEnumerable<IConfigureOptions<T>>` (the base interface) and never sees a named-only registration.
- **Scheme names (`MicrosoftUsersHD365`, `OktaUsers`, `MicrosoftUsers`, `JumpCloudUsers`) are persisted in the Umbraco database** via external-login records. Renaming them orphans every existing back-office user. Treat as a public contract.
- **`OnAutoLinking` / `OnExternalLogin` callbacks run outside any DI scope.** `Providers/PhCreative/PhCreativeSsoExtensions.cs` snapshots `PhCreativeAuthOptions` at registration time for this reason. Don't refactor it to capture `IOptionsMonitor` in the closure — it will throw at runtime.
- **Provider-supplied callbacks must be passed as `Func<ILoggerFactory, …>` factories, not as already-built delegates.** The registrar invokes the factory from inside the configurator's DI-resolved `Factory(sp)` so the callback closes over an `ILogger` resolved at that point. If you "simplify" this back to a plain `Action<…>` you lose logging in the callback and have no clean way to get an `ILogger` (the callback runs outside DI).

## State of play

- **Ph.Auth is back-office only.** PhCreative is verified end-to-end. Okta / Microsoft / JumpCloud back-office share the same scaffold but have not been smoke-tested in this codebase; treat as code-equivalent, not validated.
- **Member auth lives in `Ph.ContentApi.Auth`**, not here. Ph.Auth used to ship a scaffolded `AddXxxMemberSso` surface that wired into Umbraco's `MemberExternalLoginProviderOptions`, but it was never exercised and the headless model went a different direction (custom OAuth 2.0 + PKCE server). That surface has been removed; do not reintroduce it.

## When changing config shape

Existing config section keys (`ClientSSO:Okta`, `ClientSSO:Microsoft`, `ClientSSO:JumpCloud`, `PhCreative:AzureSSO`) and the `Ph.ConfigProviders` keys (`PhCreative:AzureSSO:Credentials:ClientId|ClientSecret|TenantId`) are part of the deployed contract. New properties must be optional with defaults that preserve current behaviour.
