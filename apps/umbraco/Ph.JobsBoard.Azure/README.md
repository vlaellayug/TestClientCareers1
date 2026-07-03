# Ph.JobsBoard.Azure

Azure AI Search implementation for the JobBoard feature.

This project adapts Azure job search/index data to the provider-neutral contracts in `Ph.JobsBoard`. It owns Azure-specific search, facets, mapping, caching, content finding, URL generation, related jobs, tracking, and XML feed services.

## Boundaries

- Keep provider-neutral contracts and content models in `Ph.JobsBoard`.
- Keep Content API controllers in `Ph.ContentApi`.
- Keep generic Azure Search infrastructure in `Ph.Azure.Search` or `Ph.Azure.Import`.
- Register Azure-specific services through this project's composer.

## Dependency Direction

This project depends on `Ph.JobsBoard`; `Ph.JobsBoard` should not depend on this project.

## Multilingual support

Optional, opt-in delivery of multilingual job search and detail content from a single index. Off by default — see [MULTILINGUAL.md](MULTILINGUAL.md) for the rationale, the hybrid shape (suffixed fields for searchable content, `LocalizedFields[]` for filterable lookups), and configuration.
