# Ph.EasyApply.Api

HTTP-facing application API host for the generic ATS pipeline.

## Purpose

This project owns the web layer for the application flow. It sits on top of `Ph.EasyApply` and exposes the versioned API, Swagger configuration, antiforgery handling, request filters, logging, CRM/GEM integration, and completion-data plumbing used by the careers site.

## Current Areas

- `Controllers` for generic application, CV parsing, mock submission, and CRM endpoints
- `Filters` for model-state handling, exception mapping, Swagger operation metadata, and antiforgery
- `Services` for submission orchestration, completion-data storage, and cookie correlation
- `Logging` for PI-safe application auditing and retention
- `Gem` for CRM integration support

## Public API

- `/jobsapi/v1/application/...` for generic application form, lookup, validation, status, submission, mock, and CRM endpoints
- `/jobsapi/v1/parse/...` for CV parsing endpoints

The controller contract is ATS-agnostic. Provider-specific mapping, source resolution, and parsing logic live in `Ph.EasyApply`.

## Feature Flags

- `Features:ApplicationForms` enables the generic application API
- `Features:CVParsing` enables the CV parsing endpoint
- `Features:CrmCandidateCreation` enables CRM candidate creation

## Completion Data

Successful generic submissions store a short-lived `ApplyData` record via `IApplicationDataService`. The completion payload is used by the headless Content API to personalize the thank-you page and is retrieved with `applicationId` plus `completionHash`.

## Logging

PI-safe operational logging is stored for application submissions and maintained with the logging cleanup service. See [`Logging/readme.md`](./Logging/readme.md) for details.

## API

See [API.md documentation](./API.md) for the API and related use.

## DEV API

See [APU.dev.md documentation](./API.Dev.md) for how to test the API locally in development.


