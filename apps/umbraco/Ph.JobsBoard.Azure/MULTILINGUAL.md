# Multilingual Job Search

Optional, opt-in support for delivering job search results and job detail pages in multiple languages from a single Azure AI Search index. Default behaviour (`MultilingualSearchOptions.Enabled = false`) is identical to a single-language site — no fields are selected, substituted, or translated, and there is zero behavioural drift.

> **Index rebuild required.** This feature adds new properties to `AzureJob`, `AzureJobResult`, `AzureJobTeam`, and `AzureJobLocation`. The Azure Search index schema is generated from the `AzureJob` model in `Ph.Azure.Search.Services.IndexManagementService`, so existing indexes need to be **dropped and rebuilt** before the new fields can be populated. Run the index management endpoint (or recreate the index manually) and follow with a full reimport.

## Why a hybrid shape

Three kinds of localised content need three different shapes in the Azure Search index:

1. **Searchable, full-text fields** — `Title`, `Description`. A user searches "ingeniero" in Spanish and expects the Spanish-stemmed analyzer to match "ingenieros". This requires a *dedicated field per language* (`Title_Es`, `Description_Es`, `Title_De`, etc.) so each can declare its own analyzer:

    ```csharp
    [SearchableField(AnalyzerName = LexicalAnalyzerName.Values.EsMicrosoft)]
    public string Title_Es { get; set; } = string.Empty;
    ```

    Azure Search applies analyzers per-field, so a single shared field with mixed-language values would lose stemming and tokenisation quality.

2. **Top-level filterable lookup fields** — `ContractType`, `EmploymentType`, `WorkPattern`, `ExperienceLevel`, `Company`, `Division`. These are facet values displayed in filter UI; users don't run free-text searches against them. A flat `(Field, Culture, Value)` collection is enough:

    ```csharp
    public AzureJobLocalizedField[] LocalizedFields { get; set; } = [];
    ```

    Sites can declare any number of cultures and any subset of fields without growing the index schema. There's no analyzer concern because these values are filtered, not searched.

3. **Complex array fields** — `Teams[]`, `Locations[]`. A job has multiple teams and multiple locations, each with its own structural fields (`Name` + `SubTeam`; `City` + `Region` + `Country` + `LocationPoint`). Translations have to stay paired with the right element — you can't put a single "translated city" at the top of the document because there might be three locations and only one of them is in Madrid.

    The fix is a per-element `Localizations[]` collection on the complex type itself:

    ```csharp
    public sealed class AzureJobLocation
    {
        public string? City { get; set; }
        public string? Region { get; set; }
        public string? Country { get; set; }
        // ... existing fields

        public AzureJobLocationLocalization[] Localizations { get; set; } = [];
    }
    ```

    Each element carries its own translations, the structural relationship is preserved (including `LocationPoint`, postal codes, etc.), and **filters keep using the canonical fields** — facet counts stay accurate regardless of culture, and a click on the "Madrid" facet still matches all jobs filed against canonical "Madrid".

Forcing one shape on all three produces bad outcomes:

- Hardcoding `ContractType_Es / ContractType_Fr / ContractType_De / ContractType_Pl ...` bloats the schema and the model with fields most sites won't use.
- Flattening `Title` into the array loses per-language search quality.
- Putting `Locations` translations into the top-level `LocalizedFields[]` loses the structural pairing between translated city and lat/lng.

The hybrid keeps each kind of field in the right shape.

## Resolution order

`AzureJobCultureExtensions.GetCulturePropertyValue(job, field, culture)` resolves a value in three steps:

1. **`AzureJobResult.LocalizedFields`** — case-insensitive match on `Field` + exact `Culture`, then falls back to a base-language match (e.g. `es-MX` → entries with `Culture = "es"`).
2. **Suffixed property** on the runtime type (e.g. `Title_Es`, `Title_De`) — looked up via reflection, results cached as compiled delegates per `(Type, Field, Culture)`.
3. **Base property** — the original field value.

Because the resolver checks `LocalizedFields` first and the suffixed property second, a site can use either or both. The same call site works for `Title` (resolved via the suffixed property) and `ContractType` (resolved via `LocalizedFields`) without the caller knowing which shape backs which field.

There is no hardcoded language whitelist — any culture that the site declares in `MultilingualSearchOptions.SupportedCultures` is accepted. The previous `es / fr / pl / bg` switch is gone.

## How to enable it

### 1. Configure `MultilingualSearchOptions`

In `appsettings.json` under the `Ph` section:

```json
"Ph": {
  "Multilingual": {
    "Enabled": true,
    "DefaultCulture": "en-US",
    "SupportedCultures": [ "es", "fr-CA" ],
    "LocalizedDisplayFields": [ "Title", "Description", "ContractType", "EmploymentType" ],
    "LocalizedFacetFields": [ "contractTypes", "employmentTypes", "cities", "countries" ],
    "LocalizeTeamDisplay": true,
    "LocalizeLocationDisplay": true
  }
}
```

| Property | Purpose |
|----------|---------|
| `Enabled` | Master switch. When `false` (default) every multilingual code path is a no-op. |
| `DefaultCulture` | The culture that the base property already holds. Requests for this culture skip substitution. |
| `SupportedCultures` | The list the site recognises. Anything outside this list is treated as the default culture (no substitution). |
| `LocalizedDisplayFields` | Field names on `AzureJobResult` / `AzureJob` whose values should be substituted on result objects before they leave the API. This list can include fields backed by suffixed index properties (`Title_Es`) and fields backed by `LocalizedFields[]` (`ContractType`). Query selection only includes suffixed fields that actually exist on the index model; lookup-backed fields are resolved from `LocalizedFields[]`. |
| `LocalizedFacetFields` | Lookup *file* names (e.g. `contractTypes`, `cities`, `teams`) whose translated labels should be emitted as `*.localized.json` during import-time lookup generation. Filter values remain canonical; only the response `Label` is localised. |
| `LocalizeTeamDisplay` | When true, walks `Teams[]` and substitutes `Name` / `SubTeam` from each team's `Localizations[]` collection. |
| `LocalizeLocationDisplay` | When true, walks `Locations[]` and substitutes `City` / `Region` / `Country` from each location's `Localizations[]` collection. Does **not** touch `LocationPoint`, `PostalCode`, etc. |

Binding happens automatically in `SearchComposers` — sites don't need to wire it up.

### 2. Populate localised values during import

The shape your ATS mapper writes determines the resolution path:

```csharp
// Searchable display fields — write to the suffixed property.
job.Title_Es = sourceTitleEs;
job.Description_Es = sourceDescriptionEs;

// Filterable lookup fields — write to LocalizedFields.
job.LocalizedFields =
[
    new AzureJobLocalizedField { Field = nameof(AzureJob.ContractType), Culture = "es", Value = "Tiempo Completo" },
    new AzureJobLocalizedField { Field = nameof(AzureJob.EmploymentType), Culture = "es", Value = "Permanente" }
];
```

For complex array fields, write to each element's own `Localizations[]`:

```csharp
job.Locations =
[
    new AzureJobLocation
    {
        City = "London",
        Region = "Greater London",
        Country = "United Kingdom",
        // ... canonical fields used for filtering, lat/lng, etc.
        Localizations =
        [
            new AzureJobLocationLocalization { Culture = "es", City = "Londres", Country = "Reino Unido" }
        ]
    }
];

job.Teams =
[
    new AzureJobTeam
    {
        Name = "Engineering",
        SubTeam = "Backend",
        Localizations =
        [
            new AzureJobTeamLocalization { Culture = "es", Name = "Ingeniería", SubTeam = "Servidor" }
        ]
    }
];
```

Leaving any of `City` / `Region` / `Country` (or `Name` / `SubTeam`) `null` on a localisation entry preserves the canonical value — useful when only some fields have translations available.

`Ph.Import.Ats.WorkdayDirect` and `Ph.Import.Ats.FakeAts` both already write to `Title_Es` / `Description_Es`. Sites that pull localised lookup values from the ATS extend their mappers to populate `LocalizedFields`, `Teams[].Localizations`, and `Locations[].Localizations`.

### 3. (Optional) Register a translator for lookup labels

Filter UI labels often need translating even when the underlying ATS only ships English values. `IJobLookupTranslator` (in `Ph.Import.Core.Localization`) is a hook the lookup generator calls during import. The default registration is `NullJobLookupTranslator`, which returns an empty dictionary for every input — so nothing happens until a site replaces it:

```csharp
// Site composer
builder.Services.AddSingleton<IJobLookupTranslator, AzureTranslatorLookupTranslator>();
```

`Ph.Cognition` (Azure AI Translation, already in the solution) is the natural backing for this. With a real translator registered and `LocalizedFacetFields` populated, `AzureLookupGenerationServiceBase` writes a `{lookupName}.localized.json` file alongside the existing flat `{lookupName}.json` containing `LocalizedLookupOption` records (`Value` + `Label` + `Labels` dictionary).

`JobBoardDataService.GetLocalizedOptions(lookupName)` reads those files at runtime; `ILookupLabelResolver.Resolve(option, culture)` projects them with exact → base-language → default fallback. `JobBoardDataService.GetJobSearchLookUps(...)` exposes those resolved labels as maps keyed by canonical value, and `FilterFieldConfiguration` uses those maps so API filter options keep `Value = "Full Time"` while returning `Label = "Tiempo Completo"` for the requested culture. This keeps Azure filters and facet count merging stable while localising the UI text.

## Adding more searchable languages

The base ships with `Title_Es` / `Description_Es` because Spanish is the most common second language for our installs and we wanted a working reference shape. Adding more is a per-site concern:

1. Derive `AzureJobResult` (or use an existing site-specific type) and declare new suffixed properties:

    ```csharp
    public sealed class SiteAzureJobResult : AzureJobResult
    {
        [SearchableField(AnalyzerName = LexicalAnalyzerName.Values.DeMicrosoft)]
        public string Title_De { get; set; } = string.Empty;
    }
    ```

2. Do the same for `Description_De` on a derived `AzureJob` if the detail page needs it.

3. Add `"de"` to `SupportedCultures` and `"Title"`, `"Description"` already covers the new field via the resolver — no other code change is needed.

`AzureJobCultureExtensions` resolves `Title_De` automatically through the reflection path; the compiled-delegate cache makes repeat lookups effectively free.

## Where each piece lives

| Concern | Project | Type |
|---------|---------|------|
| Config DTO | `Ph.Azure.Search` | `MultilingualSearchOptions` |
| Localised-fields collection model | `Ph.Azure.Search` | `AzureJobLocalizedField` |
| Resolution + cache | `Ph.Azure.Search` | `AzureJobCultureExtensions` |
| Result-side substitution | `Ph.JobsBoard` | `IJobResultLocalizer` / `JobResultLocalizer` |
| Lookup label resolution | `Ph.JobsBoard` | `ILookupLabelResolver` / `LookupLabelResolver` |
| Translator hook (import-time) | `Ph.Import.Core.Localization` | `IJobLookupTranslator` (default `NullJobLookupTranslator`) |
| Lookup-file shape | `Ph.Import.Core.Localization` | `LocalizedLookupOption` |
| Translated-lookup file emission | `Ph.Azure.Import` | `AzureLookupGenerationServiceBase` |
| Read-side lookup loading + label maps | `Ph.JobsBoard` | `JobBoardDataService.GetLocalizedOptions` / `GetJobSearchLookUps` |
| Filter option label projection | `Ph.JobsBoard` | `FilterFieldConfiguration` |
| Field selection in queries | `Ph.JobsBoard.Azure` | `AzureJobSearchQueryBuilder` (selects `LocalizedFields` plus existing suffixed fields only) |
| Substitution at API boundary | `Ph.ContentApi` | `JobSearchApiController` (calls `IJobResultLocalizer.ApplyAll`) |
| Substitution on detail page | `Ph.JobsBoard.Azure` | `AzureJobMapperService` (calls `IJobResultLocalizer.Apply`) |

## Back-compat: `UseCultureSpecificFields`

The old `AzureSearchConfig.UseCultureSpecificFields` flag still works. When set to `true` and `MultilingualSearchOptions.Enabled` is `false`, the localizer falls back to substituting just `Title` and `Description` from the suffixed properties — matching the pre-refactor behaviour exactly. Sites can migrate to `MultilingualSearchOptions` at their own pace.

The two flags are not exclusive: with `MultilingualSearchOptions.Enabled = true`, the new path takes over and the legacy flag is ignored.

## Defaults are no-ops

This is the central design rule. With no configuration:

- `MultilingualSearchOptions.Enabled` is `false`.
- `AzureJobSearchQueryBuilder` selects only the standard field list — no `Title_Es`, no `LocalizedFields`.
- `JobResultLocalizer.Apply` and `ApplyAll` early-return without touching the result.
- `AzureLookupGenerationServiceBase` writes only the flat lookup files, never `*.localized.json`.
- `AzureJobMapperService` calls `Apply`, which is a no-op.

A site that doesn't need multilingual support pays nothing — no extra Azure Search bandwidth, no extra file I/O, no extra reflection. The opt-in surface is a single config block.

## Example Mapper

See [Workday Content Mapper Service](../Ph.Import.Ats/WorkdayDirect/WorkdayContentMapperService.cs) for an example of mapping.
