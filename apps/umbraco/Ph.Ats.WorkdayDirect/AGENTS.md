# AGENTS.md

Integrates Happydance with Workday ATS using SOAP, selected REST endpoints, and OAuth2.

Use [README.md](README.md) for setup and product-level context.

## What Matters Here

- `Auth`
  - OAuth token retrieval and bearer token attachment.
  - Tokens are cached in memory per resolved credential set.
  - Token refresh is coordinated to avoid concurrent refresh storms for the same credentials.
  - 1 refresh token per language

- `Config`
  - `WorkdayConfig` is the source of truth for `DefaultLanguageCode`, `RefreshTokens`, endpoint derivation, mapping, apply settings, and `Resilience`.
  - `WorkdayLookupFilters` holds optional exact-match exclusions for Workday lookup lists so bad reference values are removed before caching. The same exclusions are also applied in `IntegrationsService.FindWorkdayReferenceAsync`, so default reference resolution (e.g. the default Language Ability Type sent on `Put_Candidate`) cannot select a value the tenant has disabled. `Get_References` returns the global list, which may include tenant-disabled values (e.g. `Overall`/`Comprehension` for `Language_Ability_Type_ID`); sending one is rejected. See README `LookupFilters`.
  - `WorkdayConfigSetup` validates config and freezes derived endpoints.

- `Soap`
  - `WorkdaySoapClient` sends XML templates to derived Workday SOAP endpoints.
  - Service wrappers in `Services` build paged SOAP requests through `SoapServiceBase`.

- `Rest`
  - `WorkdayRestClient` is used for targeted REST calls such as questionnaire RaaS and phone validation.

- `Services`
  - `JobService.GetAllJobsGroupedByLanguageAsync` runs configured languages in parallel.
  - `JobService.GetAllJobsAsync` fans out multiple Workday calls in parallel for one language.
  - Secondary-language failures are tolerated; default-language failures abort the grouped import.

- `EasyApply`
  - Contains the Workday implementation of the generic application pipeline.
  - `WorkdayDirectApplicationProviderAdapter` should stay as the coordinator.
  - `WorkdayApplicationFormBuilder` owns generic form/render contract assembly.
  - `WorkdayApplicationSubmissionMapper` owns generic submission to Workday payload mapping.
  - The generic application path consumes `ApplicationFormSourceData` supplied externally; it must not fetch all jobs directly.
  - Preferred name is gated by `WorkdayApply.CollectPreferredName` (default off). This flag mirrors the tenant's "Collect Preferred Names" setting — Workday rejects the whole `Put_Candidate` request if a `Preferred_Name` is sent while that tenant setting is off. The flag must gate BOTH the form fields (`WorkdayApplicationFormBuilder`) and the SOAP payload (`ApplicationRequestCreator`); do not send `Preferred_Name` on the request when the flag is off, even if a value is present. Only First/Last name are sent (no country-specific name components). `Preferred_Name` reuses the legal `Name_Detail_Data`, so Workday requires BOTH First_Name and Last_Name whenever the element is present — a partial preferred name is rejected with "Last_Name is required". When only one preferred component is supplied, `ApplicationRequestCreator` falls back to the corresponding legal value for the other. See README `Apply > CollectPreferredName`.
  - Street address (`Address_Line_1`) is gated by `WorkdayApply.CollectStreetAddress` (default off). `Address_Line_1` is a globally scoped address component, but Workday validates address components per country and rejects the whole `Put_Candidate` request if it is invalid for the resolved country. Like preferred name, the flag must gate BOTH the form field (`WorkdayApplicationFormBuilder`) and the SOAP payload (`ApplicationRequestCreator`); do not send `Address_Line_1` when the flag is off. `LocationData.ShouldSerializeAddressLine1` also omits an empty value. See README `Apply > CollectStreetAddress`.
  - Language Ability Type and Language Proficiency dropdowns are gated by `WorkdayApply.CollectLanguageAbility` (default off). The global `Language_Ability_Type_ID` and `Language_Proficiency_ID` reference lists include values outside the tenant's configured levels, which Workday rejects on `Put_Candidate`. Like preferred name, the flag must gate the form fields (`WorkdayApplicationFormBuilder`); the SOAP payload (`ApplicationRequestCreator.MapCandidateLanguages`) uses the candidate's selected ability type when present (else the filtered default ability type) and only sends `Language_Proficiency_Reference` when a value was supplied (a null reference is omitted from the XML). Before enabling, restrict both lookups to the tenant's enabled values via `WorkdayLookupFilters` `AllowedIds` for `Language_Ability_Type_ID` and `Language_Proficiency_ID` — for Aristocrat the enabled proficiency levels are Beginner/Intermediate/Advanced. The `languageAbility`/`languageProficiency` lookups resolve through `WorkdayDirectApplicationProviderAdapter` to `IWorkdayLookupService.GetLanguageAbilityTypeAsync`/`GetLanguageProficiencyAsync`.
  - The resume attachment (`Resume_Attachment_Data`) sends a `Mime_Type_Reference` typed as `Content_Type_ID` (e.g. `application/pdf`), populated from the uploaded file's `ContentType` in `ApplicationRequestCreator.MapCvAttachment`. Without it Workday shows no file icon and forces a download instead of an inline preview. The reference ID type is `Content_Type_ID`, NOT a `WID`. It is omitted when no content type is supplied.

## Resilience

- HTTP pipeline registration lives in `Ph.Import.Ats.WorkdayDirect/WorkdayComposer`.
- Shared retry, timeout, and circuit-breaker behavior lives in `Ph.Import.Ats.WorkdayDirect/WorkdayHttpResiliencePolicies`.
- Shared request throttling lives in `WorkdayRequestThrottle` and `WorkdayRequestThrottleHandler`.
- SOAP and REST requests must acquire the bearer token before entering the shared throttle. Be careful not to reverse that order.

## Agent Guidance

- Prefer small, reversible changes in auth, config, or HTTP registration before changing business orchestration.
- Do not guess Workday request/response shapes. Use the existing XML templates and DTOs as source of truth.
- When updating docs, keep `README.md` for setup and behaviour, and keep this file focused on implementation guidance only.
- If you change request throttling, retry behaviour, or token caching, update both `README.md` and the Workday resilience tests in `Ph.Ats.WorkdayDirect.Tests.Import.WorkdayResilienceTests`
- If you change lookup filtering rules, add or update tests in `Ph.Ats.WorkdayDirect.Tests.Services.WorkdayLookupServiceTests`.
- Do not add Azure dependencies here for generic application forms. Azure-backed form seed resolution belongs in `Ph.EasyApply`.
- Keep ATS-specific normalization and submission mapping here; keep orchestration and source selection out of this project.
- Workday documentation is mostly gated behind logins. DO NOT ASSUME or guess Workday behaviour based on other APIs. If you need to understand Workday-specific behavior, ask for help or access to documentation before implementing. If in doubt, ASK.
- Add tests to the dedicated `Ph.Ats.WorkdayDirect.Tests` project and NOT `Ph.Tests`.
