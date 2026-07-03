# AGENTS.md - Ph.JobsBoard

## Purpose

Provider-neutral JobBoard feature code.

## Rules

- Put JobBoard content models, blocks, render controllers, common services, search criteria, facets, and API models here.
- Do not add Azure AI Search or Google Talent Solutions implementation details here.
- Do not add Content API controllers here; API endpoints live in `Ph.ContentApi`.
- Do not move generic site content models from `Ph.Modules` unless they are genuinely JobBoard-owned.
- Preserve Umbraco aliases, routes, JSON-facing model properties, and existing public behavior.

## Folder Guidance

- `Api`: JobBoard API models and filter configuration.
- `Content`: Umbraco document/page models.
- `Search`: provider-neutral search criteria and lookup types.
- `Facets`: provider-neutral faceting contracts.
- `Services/Abstractions`: interfaces consumed by Content API, provider projects, and common JobBoard services.
- `Services`: common or base implementations that are not provider-specific.

## Dependency Guidance

`Ph.JobsBoard` may be referenced by `Ph.ContentApi`, `Ph.JobAlerts`, import projects, and provider projects. It must not reference `Ph.JobsBoard.Azure` or `Ph.JobsBoard.Gts`.
