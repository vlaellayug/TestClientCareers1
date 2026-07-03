# Ph.JobsBoard.Gts

Google Talent Solutions implementation for the JobBoard feature.

This project adapts GTS job data to the provider-neutral contracts in `Ph.JobsBoard`. It owns GTS-specific search, mapping, caching, content finding, URL generation, related jobs, tracking, and XML feed services.

## Boundaries

- Keep provider-neutral contracts and content models in `Ph.JobsBoard`.
- Keep Content API controllers in `Ph.ContentApi`.
- Keep generic GTS API/import concerns in `Ph.Gts.Api` or `Ph.Gts.Import`.
- Register GTS-specific services through this project's composer.

## Dependency Direction

This project depends on `Ph.JobsBoard`; `Ph.JobsBoard` should not depend on this project.
