# Ph.ContentApi.Contracts

Shared contracts for the Happydance Content API.

This project contains the small API surface that other projects may consume without taking a dependency on the Content API implementation. It includes route constants, API attributes, base controller types, shared DTOs, serialization models, and lightweight helpers used by content models and feature projects.

## Boundaries

- Keep this project implementation-light.
- Do not add controllers, composers, Swagger setup, Examine components, preview controllers, or serialization pipeline implementation here.
- Do not depend on feature implementation projects such as `Ph.ContentApi`, `Ph.JobsBoard.Azure`, or `Ph.JobsBoard.Gts`.
- Preserve route attributes, DTO property names, and public behavior because they shape API contracts.
- Tests go in `Ph.ContentApi.Tests`.

## Use When

- A type is needed by both `Ph.ContentApi` and another project.
- A content model or feature project needs a Content API attribute, DTO, or small helper.
- Moving the type into `Ph.ContentApi` would create an unnecessary dependency on API implementation.
