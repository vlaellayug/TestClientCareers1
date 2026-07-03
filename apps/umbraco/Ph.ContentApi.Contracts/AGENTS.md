# AGENTS.md - Ph.ContentApi.Contracts

## Purpose

Shared Content API contracts and lightweight helpers.

## Rules

- Keep this project free of API implementation details.
- Do not add MVC controllers, Umbraco composers, Swagger configuration, preview UI, Examine indexing, or serialization pipeline services here.
- Prefer stable, contract-focused types: attributes, base controller support, DTOs, route constants, and small extension helpers.
- Avoid references to feature implementation projects.
- Preserve namespaces, route constants, JSON-facing model properties, and public API behavior unless a breaking change is explicitly requested.

## Related Projects

- `Ph.ContentApi` owns API implementation.
- `Ph.Modules` owns shared Umbraco content models and blocks.
- `Ph.JobsBoard` owns JobBoard contracts and provider-neutral feature code.
