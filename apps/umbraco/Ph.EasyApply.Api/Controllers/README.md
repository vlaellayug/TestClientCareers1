# Application API Controllers

This folder contains the versioned HTTP controllers for the headless application API.

## Current Controllers

- `ApplicationFormApiController`
  - `GET /jobsapi/v1/application/forms/{jobId}`
  - `GET /jobsapi/v1/application/status`
- `ApplicationLookupApiController`
  - `POST /jobsapi/v1/application/lookups/{sourceKey}`
  - `POST /jobsapi/v1/application/validation/{validatorKey}`
- `ApplicationSubmissionApiController`
  - `POST /jobsapi/v1/application/submissions`
  - `GET /jobsapi/v1/application/antiforgerytoken`
- `MockApplicationApiController`
  - development-only mock submission endpoints under `/jobsapi/v1/application/dev/...`
- `CrmCandidateApiController`
  - CRM candidate creation under `/jobsapi/v1/application/crm/...`
- `GenericCvParserApiController`
  - CV parsing endpoints under `/jobsapi/v1/parse/...`

## Responsibilities

The controllers should stay thin and focus on HTTP orchestration only:

- bind route, query, body, and header data
- call the orchestrator or submission service
- return the result

Validation, exception mapping, submission auditing, and submission-group cookie policy are handled by dedicated filters and services outside the controller layer.
