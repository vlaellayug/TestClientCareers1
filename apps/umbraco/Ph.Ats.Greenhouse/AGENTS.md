# AGENTS.md

This project integrates Happydance with Greenhouse ATS JobBoard API and optionally Harvest API using REST.

JobBoard API doesn't require authentication apart from if job application forms are enabled, in which case an API key is used.

Harvest API also requires an API key, but isn't usually used.

Use [readme.md](readme.md) for setup and product-level context. This file should stay short and code-oriented.

## What Matters Here

- `HttpRest`
  - `JobBoardRestClient` is used for REST requests to JobBoard API
  - `HarvestRestClient` is used for REST requests to Harvest API
  - `ApiKeyTokenService` is used to add optional API key to requests, such as application form endpoints

- `Services`
  - `GreenhouseJobBoardService` fetches jobs and locations and submits applications
  - `GreenhouseListService` fetches "lookup" values for application form dropdowns

- `EasyApply`
  - Contains the Greenhouse implementation of the generic Easy Apply application pipeline.
  - `GreenhouseApplicationProviderAdapter` should stay as the coordinator.
  - `GreenhouseApplicationFormBuilder` owns generic form/render contract assembly.
  - `GreenhouseApplicationSubmissionMapper` owns generic submission to Workday payload mapping.
  - The generic application path consumes `ApplicationFormSourceData` supplied externally; it must not fetch all jobs directly.

## Dependency Injection

- DI and HTTP pipeline registration lives in `Ph.Import.Ats.Greenhouse/GreenhouseComposer`

## Agent Guidance

- Prefer small, reversible changes in auth, config, or HTTP registration before changing business orchestration.
- Do not guess Greenhouse request/response shapes. Use the existing JSON templates and DTOs as source of truth.
- When updating docs, keep `readme.md` for setup and behaviour, and keep this file focused on implementation guidance only.
- Do not add Azure dependencies here for generic application forms. Azure-backed form seed resolution belongs in `Ph.EasyApply`.
- Keep ATS-specific normalization and submission mapping here; keep orchestration and source selection out of this project.
- Add tests to the dedicated `Ph.Ats.Greenhouse.Tests` project and NOT `Ph.Tests`.
