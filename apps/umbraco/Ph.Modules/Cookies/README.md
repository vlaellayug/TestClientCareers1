# Cookie & Script Management

The backend is cookie consent provider-agnostic. It stores and serves cookie category definitions and embedded scripts via the content API — all consent handling and provider integration lives on the frontend.

## Cookie Categories

Cookie categories are managed as content nodes in the back-office. Each category has:

- **Title** — a friendly display name
- **Description** — rich text shown to the user
- **Code** — the classification code used by the frontend consent provider
- **Necessary** — whether this category is required and cannot be opted out of

The `Code` field is the critical link between the CMS and the frontend consent provider. It must match the code the provider uses for that category. For example:

| Provider | Necessary | Analytics | Functional |
|----------|-----------|-----------|------------|
| OneTrust | `C0001` | `C0002` | `C0003` |
| Default (no provider) | `N` | `A` | `F` |

## Embedded Scripts

Scripts can be attached to any content node via the **Embedded Scripts** block list property. Each script block contains:

- **Description** — what the script does
- **Script** — the HTML/JavaScript to embed
- **Page Position** — where in the document the script should be injected (`Head`, `Body`, or `Footer`)
- **Cookie Classification** — a reference to a Cookie Category node; determines what consent is required before the script runs

### Global Scripts

Scripts added to the **Settings** node are global and will be included on every page of the site.

## Content API

Cookie categories and embedded scripts are served to the frontend as part of the standard content API response:

```
GET /umbraco/hd/api/v1/content/item/{path}
```

The `embeddedScripts` array on any content response includes each script's classification code and position. The `cookieCategories` array on the Cookie Page content type provides the full category definitions for rendering a consent UI.

The frontend is responsible for:

1. Reading the consent state from the provider (e.g. OneTrust's `OptanonConsent` cookie)
2. Matching accepted category codes against each script's `classification.code`
3. Injecting or blocking scripts accordingly
