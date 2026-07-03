# JobBoard Content API Controllers

REST API endpoints for JobBoard search, filters, lookups, details, recommendations, batch retrieval, related content, and XML feed access.

## Boundaries

These controllers live in `Ph.ContentApi` because they expose HTTP routes under `/umbraco/hd/api/v1`. They should stay thin and delegate JobBoard behavior to provider-neutral services from `Ph.JobsBoard`.

Provider-specific search behavior is implemented in:

- `Ph.JobsBoard.Azure` for Azure AI Search
- `Ph.JobsBoard.Gts` for Google Talent Solutions

Do not reference provider projects from these controllers unless the endpoint is explicitly provider-specific. Normal Content API routes should depend on `Ph.JobsBoard` abstractions.

## Main Types

| Type | Location |
|---|---|
| Search criteria and lookup models | `Ph.JobsBoard/Search` |
| Job API request/response models | `Ph.JobsBoard/Api/Models` |
| Filter metadata/configuration | `Ph.JobsBoard/Api/Configuration` |
| Facet contracts | `Ph.JobsBoard/Facets` |
| Search and JobBoard service abstractions | `Ph.JobsBoard/Services/Abstractions` |
| Azure implementation | `Ph.JobsBoard.Azure/Services` |
| GTS implementation | `Ph.JobsBoard.Gts/Services` |

## Routes

Base route:

```http
/umbraco/hd/api/v1/jobs
```

Common endpoints include:

- `POST /umbraco/hd/api/v1/jobs/search`
- `GET /umbraco/hd/api/v1/jobs/{id}`
- `POST /umbraco/hd/api/v1/jobs/recommended`
- `POST /umbraco/hd/api/v1/jobs/batch`
- `GET /umbraco/hd/api/v1/jobs/filters`
- `GET /umbraco/hd/api/v1/joblookups/*`

Preserve existing routes, request models, response shapes, and Swagger grouping when changing these controllers.

## Adding Filter Fields

Add provider-neutral API/search shape first:

1. Add query constants/properties to `Ph.JobsBoard/Search/JobSearchCriteria.cs`.
2. Add lookup shape to `Ph.JobsBoard/Search/JobSearchLookUps.cs` if the filter has lookup values.
3. Add facet shape to `Ph.JobsBoard/Facets/JobSearchFacets.cs` if the filter supports counts.
4. Add API filter metadata in `Ph.JobsBoard/Api/Configuration/FilterFieldConfiguration.cs`.

Then update provider implementations:

1. Azure Search filtering/facets in `Ph.JobsBoard.Azure/Services`.
2. GTS search behavior in `Ph.JobsBoard.Gts/Services` if supported.
3. Import/index schema work in the relevant import/search projects when the indexed fields change.

## Testing

Run targeted Content API and JobBoard tests where present:

```powershell
dotnet test Ph.Tests\Ph.Tests.csproj --filter "FullyQualifiedName~ContentApi|FullyQualifiedName~Job" --no-restore
```

Smoke check Swagger and key routes in development:

- `/swagger/hd/swagger.json`
- `/umbraco/hd/api/v1/jobs/search`
- `/umbraco/hd/api/v1/jobs/filters`
- `/umbraco/hd/api/v1/joblookups/all`
