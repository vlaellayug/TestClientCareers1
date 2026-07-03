# AGENTS.md

This project integrates Happydance with the [Ashby ATS](https://developers.ashbyhq.com/) — RPC-style API, Basic auth, JSON envelopes (`{success, results, errors}`).

Use [README.md](README.md) for setup, API examples, and product-level context. This file should stay short and code-oriented.

## What Matters Here

- `HttpRest`
  - `AshbyRestClient` (extends `RestClientBase`) — JSON helper for all read endpoints
  - `AshbyTokenService` — adds the Basic auth header (API key as username, blank password)

- `Models`
  - `AshbyJob` / `AshbyJobPosting` / `AshbyJobBase` — typed DTOs for `jobPosting.info` / `jobPosting.list`
  - `AshbyJobForm` — focused subset returned by `IAshbyFormService.GetJobForm` (basic job + application form definition + survey definitions)
  - `AshbyApplicationFormDefinition`, `AshbyFormField`, `AshbyFieldDefinition`, `AshbySelectableValue`, `AshbySurveyFormDefinition` — Easy Apply form-shape DTOs
  - `AshbyApplicationSubmission` (and friends: `AshbyApplicationFormPayload`, `AshbyFileUploadPart`, `AshbySurveyPayload`) — mapper output
  - `AshbySubmitResponse`, `AshbyApplicationInfo`, `AshbySurveySubmitResponse` — typed responses for the three Easy Apply write endpoints
  - `AshbyResponse<T>` — the standard envelope; never bypass it

- `Services`
  - `AshbyJobBoardService` — fetches job postings + locations, used by the job import pipeline
  - `AshbyFormService` — owns the Easy Apply HTTP surface: `GetJobForm`, `SubmitApplicationForm` (multipart), `GetApplicationInfo`, `SubmitSurvey`
  - `AshbyDryRunFormService` — dev-only `IAshbyFormService` that suppresses writes (see README)
  - `AshbyEnvelope.Unwrap<TInner, TOut>` — translates the Ashby `{success, results, errors}` envelope onto `ResponseWrapper<T>`. Reuse it; do not hand-roll envelope parsing.

- `EasyApply`
  - Contains the Ashby implementation of the generic Easy Apply application pipeline.
  - `AshbyApplicationProviderAdapter` is the coordinator (form → submit → survey fan-out). Keep orchestration here; do not push it into the form service.
  - `AshbyApplicationFormBuilder` owns the generic form/render contract assembly. It deserialises `sourceData.RawQuestionnairePayload` back into `AshbyJobForm` — the source serialises the typed model so schema drift surfaces in deserialization.
  - `AshbyApplicationSubmissionMapper` owns generic-submission → Ashby payload mapping. Both application-form and survey payloads are keyed by Ashby `path`/name in practice.

## Submission Endpoint

We use `applicationForm.submit`, not `application.create`. Reasons are documented in the README. Do not switch endpoints without revisiting that decision.

Submission is `multipart/form-data` (one round trip with files inline). The presigned `file.createFileUploadHandle` JSON path is intentionally not implemented yet.

## Survey Submission

After `applicationForm.submit` succeeds and there are survey answers to send, the adapter must:

1. Call `application.info` with the `submittedFormInstanceId` to resolve the real `applicationId` and `candidateId`.
2. For each `AshbySurveyPayload`, call `surveySubmission.create`.

Survey failures are best-effort — log a warning and continue. Do not fail the whole submit because EEO data didn't post.

## Dependency Injection

- DI lives in `Ph.Import.Ats/Ashby/AshbyComposer.cs`.
- `AshbyFormService` is registered as a concrete class so the dry-run wrapper can inject it.
- `IAshbyFormService` is registered with a factory that swaps in `AshbyDryRunFormService` when `AshbyConfig.DryRunSubmissions` is `true` **and** the environment is not Production.

## Tests

- Tests live in `Ph.Ats.Ashby.Tests`, not `Ph.Tests`.
- `AshbyTestData` builds reusable `AshbyJobForm` fixtures and a stub `ICultureDictionaryFactory`.
- Three test files: form-builder, submission-mapper, provider-adapter (matches the Greenhouse layout).

## Agent Guidance

- Prefer small, reversible changes in auth, config, or HTTP registration before touching the Easy Apply orchestration.
- Do not guess Ashby request/response shapes. Always check the [Ashby reference](https://developers.ashbyhq.com/reference/introduction) first; the existing DTOs and the README JSON snippets are the local source of truth.
- Ashby returns HTTP 200 for almost everything, including business-level errors. Always check `response.Success` (or `envelope.Success` for the inner shape), never just the status code.
- Survey submissions use the field path/name. Ashby's API reference mentions field ids, but live submissions can reject the job-posting form field UUIDs with `survey_form_field_not_found`.
- Keep ATS-specific normalization and submission mapping here; keep orchestration and source selection out of this project.
- The form-source (`AshbyDirectApplicationFormSource`) lives in `Ph.Import.Ats/Ashby/EasyApply/` — that's where the import-side wiring belongs, not in this project.
- Do not add Azure dependencies here for generic application forms. Azure-backed form seed resolution belongs in `Ph.EasyApply`.
- When adding new Ashby endpoints, prefer `restClient.Post<AshbyResponse<T>>` + `AshbyEnvelope.Unwrap` — not raw `HttpClient` calls. `applicationForm.submit` is the documented exception (multipart).
