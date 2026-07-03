# AGENTS.md - Ph.ContentApi

## Purpose

Content API implementation for the headless Umbraco site.

## Boundaries

- This project owns API controllers, Swagger/OpenAPI configuration, preview support, the property serialization pipeline, value processors, and API implementation services.
- Shared API contracts that are consumed by other projects belong in `Ph.ContentApi.Contracts`.
- JobBoard search contracts, facets, and provider-neutral job models belong in `Ph.JobsBoard`.
- Azure or GTS provider implementation details belong in `Ph.JobsBoard.Azure` or `Ph.JobsBoard.Gts`.

## Rules

- Preserve HTTP routes, JSON shapes, Swagger grouping, and controller behavior.
- Keep controllers thin; provider-specific behavior should be behind `Ph.JobsBoard` abstractions or provider projects.
- Do not add generic content models or blocks here; those belong in `Ph.Modules` or the owning feature project.
- Use existing composer and DI patterns.
