# AGENTS.md

Integration with SAP SuccessFactors ATS via OData v2 REST API.

- OData v2 over REST
- OAuth 2.0 (production) and API Key (SAP sandbox)
- Pulls job requisitions and related entities
- Creates candidates and job applications
- Checks for duplicate applications per requisition

See `README.md` for full details. See also code comments.

---

## Project Structure

**Config** — Configuration classes bound via `IOptions`. Validated by `SuccessFactorsConfigValidator`.

**Controllers** — `SuccessFactorsDevController` generates OAuth tokens for Postman testing (dev only).

**Helpers** — Static helper classes for locale and OData.

**HttpRest** — REST client and authentication. Based on `Ph.Rest`.

**Models** — DTOs for SAP serialisation/deserialisation.

**Parsers** — OData helpers (e.g. date parsing).

**Services** — Core API services. See below.

---

## Services

`SapRestServiceBase` — Base class for all REST services; handles single and paged responses.

`JobService` — Fetches job requisitions and related data.

`ApplicationService` — Orchestrates job application submission (see flow below).

`CandidateService` — Finds and creates candidates; source of truth for candidate resolution.

`PickListService` — Returns SAP Picklist data.

`VacancyService` — Fetches open vacancies, optionally augmented.

`SapMetadataService` — Fetches application metadata, particularly key form fields.

---

## OAuth Certificate Secrets

Generated OAuth SAML assertions can load the combined PEM certificate from either:

- `OAuth.CertificatePemSettingKey` — preferred; points at a PhConfig encrypted file secret
- `OAuth.CertificatePemPath` — backwards-compatible file-system fallback

When both are configured, `CertificatePemSettingKey` wins. The validator accepts either source unless `OAuth.SamlAssertion` is configured, because a supplied assertion does not need the certificate.

Do not call path-only helpers such as `GetFullPemPath()` from checks or diagnostics unless the path fallback is definitely being used. Integration checks should respect the DB file-secret source and report the setting key.

---

## Application Submission Flow

`ApplicationService` is the entry point. High-level flow:

1. Map the incoming `JobApplicationRequest`
2. Resolve whether to reuse an existing candidate or create a new one
3. If reused with high confidence, check for a duplicate application against the same `jobReqId`
4. If not a duplicate, create the `JobApplication`

---

## Candidate Resolution

`CandidateService` owns all matching logic. Use `ResolveCandidateAsync(...)` — do not re-implement matching in callers.

`FindOrCreateCandidateAsync(...)` is a compatibility wrapper when only the final candidate is needed.

`CheckCandidateHasAppliedAsync(...)` queries `JobApplication` to detect duplicate applications.

**Matching rules:**
- Matching starts from the same-email candidate set
- An explicit `candidateId` is a hard rule: exact match → high confidence; mismatch → disqualified (do not guess)
- Separate thresholds control safe reuse vs. safe duplicate rejection
- On ambiguity, prefer creating a new candidate over attaching to the wrong profile

**New candidates** may include: core contact/identity, CV/résumé, address, education, work experience — check code for actual implementation.

`ApplicationMapper` builds SuccessFactors candidate and application payloads from the incoming request.

---

## Generic Headless Application Flow

SuccessFactors participates in the shared generic application architecture.

Key classes:

- `Ph.EasyApply\Sources\SuccessFactorsDirectApplicationFormSource` — ATS-direct source; fetches requisition and screening questions
- `SuccessFactorsApplicationProviderAdapter` — coordinator for generic SuccessFactors behaviour
- `SuccessFactorsApplicationFormBuilder` — maps live ATS data and Umbraco content into the generic JSON contract
- `SuccessFactorsApplicationSubmissionMapper` — maps generic submit payloads back into `JobApplicationRequest` so the existing candidate-resolution and duplicate-check path is reused

**Keep responsibilities split.** Umbraco content mapping stays out of this project; SuccessFactors normalisation stays out of `Ph.EasyApply`.

---

## Testing

Use `Ph.Ats.SuccessFactors.Tests` — **not** `Ph.Tests`.

When changing candidate resolution or duplicate detection, **update tests first**. Current coverage includes:

- Candidate mapping and sparse serialisation
- Candidate resolution and confidence scoring
- Duplicate-application checks
- SuccessFactors application API behaviour

If you change matching thresholds, duplicate rules, or payload shape, assume tests need updating.

`MockApplicationService` and `MockCandidateService` are available for DI-based testing. Keep mock behaviour aligned with the real services.

---

## Associated Projects

- `Ph.Import.Ats` — Contains a `SuccessFactors` folder with related classes, including `SapComposer` for DI wiring and HTTP client registration
- `Ph.EasyApply.Api` — Hosts the HTTP-facing generic application API

---

## "Live" Job Filtering — Posting State Required

The OData filter `internalStatus eq 1 and status/externalCode eq 'Live'` reflects administrative state, NOT posting state. A requisition can be administratively "Live" while having no current external posting, in which case `JobApplication` submission fails with `COE0019 Job requisition not posted or already expired` and a bundle of spurious required-field errors.

To keep the search index in sync with what SAP will actually accept applications for, `JobService.GetAllJobsAsync` augments `$expand` with `jobReqPostings`, augments `$select` with the minimal posting fields (when the configured `$select` is non-empty), and post-filters requisitions through `JobModelExtensions.HasActiveExternalPosting`. A requisition is "live" only when it has at least one posting where:

- `boardId == "_external"`
- `postingStatus` is `1` / `Posted` / `Success`, `2` / `Updated`, or `6` / `Reposted`
- `postEndDate` is `null` or strictly in the future

Controlled by `SuccessFactorsConfig.RequireActiveExternalPosting` (default `true`). Single-job fetches (`GetJobDetailAsync`) and the paged endpoint (`GetJobsPageAsync`) are **not** gated — only the bulk import / search-index path.

---

## Picklist Navigation Format (Important)

SAP's `JobApplication` validator only resolves picklist navigation properties when they are written using the **inline `{ __metadata.type, id }`** form. The URI-link form (`{ __metadata: { uri: "PicklistOption(123)" } }`) parses without an HTTP error but is silently treated as missing, surfacing as `<field> required for external candidate` in the COE0019 error.

`SapNav.FromPicklist(id)` produces the correct shape:

```json
"ethnicity": {
    "__metadata": { "type": "SFOData.PicklistOption" },
    "id": "87871"
}
```

Do **not** revert to the URI-link form, even if other SAP docs show it for `GET` responses or deferred references. Writes need the inline form.

---

## Apply-Template Entity Name Resolution (Important)

The requisition's numeric `appTemplateId` (e.g. `242`) does **not** match the SAP metadata entity name for the apply template (e.g. `JobAppTemplate_Application_Template`). The number appears nowhere in the entity name. So building `JobAppTemplate_{appTemplateId}` in `SuccessFactorsDirectApplicationFormSource` yields a name that does not exist.

When that name fails to resolve, `SapMetadataService.GetMergedApplyFields` returns empty and the form builder falls back to the conservative **core** field set. The merged path is where per-template required-field detection lives, so losing it means SAP-required fields (e.g. `cellPhone`, `address`, `city`, `zip`) come through the contract as **not required**, even though SAP rejects the submit with `COE0019` / `COE_GENERAL_BAD_REQUEST` (`<field> required for external candidate`).

Mitigations in place:

- `SapMetadataService.ResolveTemplateEntityName` matches the requested name against the real `JobAppTemplate_*` entities. On no exact match it uses the only template when exactly one exists, otherwise logs and falls back to core.
- `SuccessFactorsFieldSupport.FromCore` derives `Required` from `EverCreatable && AlwaysRequired` rather than hardcoding `false`, so even the fallback path surfaces SAP-required fields.

The single-template fallback assumes exactly one `JobAppTemplate_*` entity in the tenant (true for Warburtons). If a second template with a different required-field set is added, replace the fallback with a real `appTemplateId` → entity-name mapping. Regression coverage: `SuccessFactorsApplicationFormBuilderTests` (merged-path and core-fallback required-field tests).

---

## Extra-Field Render Order

Core candidate fields (firstName, addressLine1, city, country, postCode, …) are emitted by `SuccessFactorsApplicationFormBuilder` from SAP metadata at fixed weights (`Core*Order` constants, spread by 100). Configured extras (`SuccessFactors:ExtraFields:Sections[].Fields[]`) carry an optional `Order` that slots them **between** core fields — e.g. `address2` with `Order: 650` renders between `addressLine1` (600) and `city` (700). Extras without an `Order` keep the legacy position: after every core field, in declaration order. Sorting is stable per section. `gdprConsent` always renders last in the data-protection section.

When a field feeds a cascading picklist (e.g. `candidateCounty`'s parent is `areaOfUK`), keep the parent's `Order` lower than the child's so the parent value exists when the child lookup resolves.

## SAP Documentation

- [OData v2 API Overview](https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/about-sap-successfactors-odata-apis-v2?locale=en-US)
- [Picklists](https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/picklists?locale=en-US)
- [Job Requisition](https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/jobrequisition?locale=en-US)
- [Job Application](https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/jobapplication?locale=en-US)
- [Candidate & CandidateBackground](https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/candidate-and-candidatebackground?locale=en-US)
- [Job Requisition Integration Best Practices (PDF)](https://d.dam.sap.com/a/QRfrLDY/IDP_SF_RCM_JobRequisitions_August_30_2023.pdf?rc=10)
- [Candidate Sourcing Integration Best Practices (PDF)](https://d.dam.sap.com/a/KtJqa2G/IDP_SF_RCM_CandidateSourcing_Aug_30_2023.pdf?rc=10)
