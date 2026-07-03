# AGENTS.md

This file provides guidance to Agents when working with code in this repository.

## What This Project Is

**Ph.Azure.Search** is the Azure AI Search integration layer for the Happydance careers site backend. It handles job vacancy indexing, querying, filtering, and resilience for the Azure Search service. It is consumed by `Ph.Azure.Import` (for indexing) and `Ph.Modules` (for search queries).

## Architecture

### Service Layers

The project is organized as a set of nested wrappers around the Azure Search SDK:

1. **`AzureSearchService`** — primary implementation; uses `Azure.Search.Documents` SDK for standard queries, search, autocomplete, and facets. Caches first-page results for 1 minute.
2. **`AzureSearchRestService`** — REST-over-HTTP wrapper for preview API features (spell check, moreLikeThis) not yet in the SDK. Inherits from `RestClientBase` in `Ph.Rest`.
3. **`AzureSearchResilienceService`** — decorates `AzureSearchService` with a circuit breaker, timeouts, throttling detection, and graceful degradation (returns empty results rather than throwing on catastrophic failure).
4. **`SearchState`** — lock-free circuit breaker state using `Interlocked` operations. Tracks consecutive failures, open/closed circuit state, throttling events, and minimum coverage percentage.

In production DI, `AzureSearchResilienceService` wraps `AzureSearchService`. Mock implementations (`MockAzureSearchService`, `ThrottledAzureSearchService`) live in `Ph.AzureSearch.Tests/Mocks/` and are used by the test suite — they are not part of the production assembly. They override the protected virtual `AzureSearchService.ValidateDocumentKey` property to `false` so synthetic ids flow through.

### Model Hierarchy

Models inherit in a chain to avoid duplication:

```
AzureJobBase (Id, Title, Urls)
  └─ AzureJobResult (+ filtering fields: location, salary, contract, teams, etc.)
       └─ AzureJob (+ full description, questions — used for indexing)
            └─ AzureJobWithRelated (+ related jobs array)

AzureFeedJob — standalone; adapted for XML feed output
```

`AzureJobResult` is the common return type for search queries. `AzureJob` is used when writing to the index.

### Filter Builder

`ISearchFilterBuilder` / `SearchFilterBuilder` provides a fluent API for constructing OData filter strings safe for Azure Search. It is the correct way to build filter expressions — do not concatenate raw OData strings. Tests for it live under `Ph.AzureSearch.Tests/FilterBuilder/`.

### Culture-Specific Fields

When `UseCultureSpecificFields` is enabled, `AzureJobCultureExtensions` resolves culture-variant fields (e.g. `Title_Es`) via reflection with compiled delegate caching. Adding a new culture field requires updating both `AzureJob` and the extension mappings.

### DI Registration

`SearchComposers.cs` registers all services via Umbraco's composer pattern and configures the named `HttpClient` used by the REST service, including Polly retry/circuit-breaker policies.

### Key Constants

`SearchConstants.cs` holds all scoring profile names, synonym map names, suggester names, and default query parameters. Reference this before hardcoding any index-level identifiers.

## Testing Notes

The test project is `Ph.AzureSearch.Tests`. It covers:
- `FilterBuilder/` — OData expression correctness (comparisons, composition, geo, validation)
- `Models/` — serialization, document key behaviour, `SearchState` thread-safety
- `Resilience/` — stress tests for the circuit breaker under concurrent load

`MockAzureSearchService` and `ThrottledAzureSearchService` (in `Ph.AzureSearch.Tests/Mocks/`) are available for integration tests that need a search service without a live Azure endpoint.
