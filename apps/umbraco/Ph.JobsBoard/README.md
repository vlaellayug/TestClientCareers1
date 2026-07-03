# Ph.JobsBoard

Provider-neutral JobBoard feature project.

This project owns the JobBoard content models, blocks, render controllers, search criteria, API contract models, facets, common services, application page models, editor data sources, and DI registration that are not tied to a specific job search provider.

Provider-specific search, URL resolution, caching, tracking, XML feed, and mapping implementations live in `Ph.JobsBoard.Azure` or `Ph.JobsBoard.Gts`.

## Folders

| Folder | Purpose |
|---|---|
| `Api` | JobBoard API request/response models and filter metadata used by Content API endpoints |
| `Apply` | Umbraco application page models and application form support |
| `Blocks` | JobBoard content blocks |
| `Content` | Umbraco JobBoard page/document models |
| `Controllers` | JobBoard render and lookup controllers |
| `DataSources` | Contentment data sources for editor pickers |
| `Facets` | Provider-neutral facet contracts and response models |
| `Search` | Search criteria, lookup models, aliases, and saved job view models |
| `Services` | Provider-neutral service contracts, base classes, and common implementations |

## Boundaries

- Keep Azure AI Search implementation details in `Ph.JobsBoard.Azure`.
- Keep Google Talent Solutions implementation details in `Ph.JobsBoard.Gts`.
- Keep HTTP API endpoint implementation in `Ph.ContentApi`; this project can own JobBoard API models consumed by those controllers.
- Keep generic non-JobBoard content models in `Ph.Modules`.

## Dependency Direction

Expected flow:

```text
Ph.ContentApi -> Ph.JobsBoard
Ph.JobsBoard.Azure -> Ph.JobsBoard
Ph.JobsBoard.Gts -> Ph.JobsBoard
Ph.Umbraco.Web -> Ph.ContentApi + Ph.JobsBoard + provider project
```

Avoid introducing dependencies from `Ph.JobsBoard` back to provider projects.
